using AuthDemo.Application.DTOs;
using AuthDemo.Application.Interfaces;
using AuthDemo.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;

namespace AuthDemo.Application.Services;

/// <summary>
/// Implementation của IAuthService
/// Xử lý Register, Login, Google OAuth, Refresh Token
/// </summary>
public class AuthService : IAuthService
{
    private readonly DbContext _context;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly GoogleSettings _googleSettings;
    private readonly HttpClient _httpClient;

    public AuthService(
        DbContext context,
        ITokenService tokenService,
        IPasswordHasher<User> passwordHasher,
        IOptions<GoogleSettings> googleSettings,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _googleSettings = googleSettings.Value;
        _httpClient = httpClientFactory.CreateClient();
    }

    /// <summary>
    /// Đăng ký tài khoản mới
    /// </summary>
    public async Task<AuthResult> RegisterAsync(RegisterRequest request, string? ipAddress = null)
    {
        // 1. Validate
        if (request.Password != request.ConfirmPassword)
            return AuthResult.Failed("Mật khẩu xác nhận không khớp");

        if (request.Password.Length < 6)
            return AuthResult.Failed("Mật khẩu phải có ít nhất 6 ký tự");

        // 2. Check email tồn tại
        var existingUser = await _context.Set<User>()
            .FirstOrDefaultAsync(u => u.Email == request.Email.ToLower());

        if (existingUser != null)
            return AuthResult.Failed("Email đã được sử dụng");

        // 3. Tạo user mới
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.ToLower(),
            FullName = request.FullName,
            Provider = "Local",
            CreatedAt = DateTime.UtcNow
        };

        // 4. Hash password
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        // 5. Tạo tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        refreshToken.UserId = user.Id;

        // 6. Lưu database
        user.RefreshTokens.Add(refreshToken);
        _context.Set<User>().Add(user);
        await _context.SaveChangesAsync();

        // 7. Trả về kết quả
        return AuthResult.Succeeded(
            accessToken,
            _tokenService.GetAccessTokenExpiry(),
            refreshToken.Token,
            MapToUserDto(user)
        );
    }

    /// <summary>
    /// Đăng nhập bằng email/password
    /// </summary>
    public async Task<AuthResult> LoginAsync(LoginRequest request, string? ipAddress = null)
    {
        // 1. Tìm user
        var user = await _context.Set<User>()
            .FirstOrDefaultAsync(u => u.Email == request.Email.ToLower());

        if (user == null)
            return AuthResult.Failed("Email hoặc mật khẩu không đúng");

        // 2. Check provider (không cho login local nếu dùng OAuth)
        if (user.Provider != "Local")
            return AuthResult.Failed($"Vui lòng đăng nhập bằng {user.Provider}");

        // 3. Verify password
        if (string.IsNullOrEmpty(user.PasswordHash))
            return AuthResult.Failed("Tài khoản chưa có mật khẩu");

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return AuthResult.Failed("Email hoặc mật khẩu không đúng");

        // 4. Tạo tokens mới
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        refreshToken.UserId = user.Id;

        // 5. Revoke tất cả refresh tokens cũ
        await RevokeAllTokensForUser(user.Id, ipAddress, "Replaced by new login");

        // 6. Lưu token mới
        _context.Set<RefreshToken>().Add(refreshToken);
        await _context.SaveChangesAsync();

        return AuthResult.Succeeded(
            accessToken,
            _tokenService.GetAccessTokenExpiry(),
            refreshToken.Token,
            MapToUserDto(user)
        );
    }

    /// <summary>
    /// Đăng nhập bằng Google OAuth
    /// </summary>
    public async Task<AuthResult> GoogleLoginAsync(string idToken, string? ipAddress = null)
    {
        // 1. Verify Google ID Token
        var googleUser = await VerifyGoogleToken(idToken);
        if (googleUser == null)
            return AuthResult.Failed("Google token không hợp lệ");

        // 2. Tìm hoặc tạo user
        var user = await _context.Set<User>()
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Email == googleUser.Email.ToLower());

        if (user == null)
        {
            // Tạo user mới từ Google
            user = new User
            {
                Id = Guid.NewGuid(),
                Email = googleUser.Email.ToLower(),
                FullName = googleUser.Name,
                AvatarUrl = googleUser.Picture,
                Provider = "Google",
                ProviderId = googleUser.Id,
                CreatedAt = DateTime.UtcNow
            };
            _context.Set<User>().Add(user);
        }
        else
        {
            // Update thông tin từ Google nếu cần
            if (user.Provider != "Google")
            {
                // User đã đăng ký bằng email → link với Google
                user.Provider = "Google";
                user.ProviderId = googleUser.Id;
            }
            user.AvatarUrl = googleUser.Picture;
            user.UpdatedAt = DateTime.UtcNow;
        }

        // 3. Tạo tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        refreshToken.UserId = user.Id;

        // 4. Revoke old tokens
        await RevokeAllTokensForUser(user.Id, ipAddress, "Replaced by Google login");

        // 5. Lưu
        _context.Set<RefreshToken>().Add(refreshToken);
        await _context.SaveChangesAsync();

        return AuthResult.Succeeded(
            accessToken,
            _tokenService.GetAccessTokenExpiry(),
            refreshToken.Token,
            MapToUserDto(user)
        );
    }

    /// <summary>
    /// Làm mới Access Token bằng Refresh Token
    /// </summary>
    public async Task<AuthResult> RefreshTokenAsync(string refreshToken, string? ipAddress = null)
    {
        // 1. Tìm refresh token
        var token = await _context.Set<RefreshToken>()
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == refreshToken);

        if (token == null)
            return AuthResult.Failed("Token không tồn tại");

        if (!token.IsActive)
        {
            // Token đã bị revoke hoặc hết hạn
            // Nếu bị revoke → có thể là token bị đánh cắp → revoke tất cả
            if (token.IsRevoked)
            {
                // Revoke tất cả tokens của user (security measure)
                await RevokeAllTokensForUser(token.UserId, ipAddress, "Attempted reuse of revoked token");
            }
            return AuthResult.Failed("Token đã hết hạn hoặc bị thu hồi");
        }

        // 2. Tạo tokens mới (rotation)
        var user = token.User;
        var newAccessToken = _tokenService.GenerateAccessToken(user);
        var newRefreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        newRefreshToken.UserId = user.Id;

        // 3. Revoke token cũ
        token.RevokedAt = DateTime.UtcNow;
        token.RevokedByIp = ipAddress;
        token.RevokedReason = "Replaced by new token";
        token.ReplacedByToken = newRefreshToken.Token;

        // 4. Lưu token mới
        _context.Set<RefreshToken>().Add(newRefreshToken);
        await _context.SaveChangesAsync();

        return AuthResult.Succeeded(
            newAccessToken,
            _tokenService.GetAccessTokenExpiry(),
            newRefreshToken.Token,
            MapToUserDto(user)
        );
    }

    /// <summary>
    /// Thu hồi Refresh Token (logout)
    /// </summary>
    public async Task<bool> RevokeTokenAsync(string refreshToken, string? ipAddress = null)
    {
        var token = await _context.Set<RefreshToken>()
            .FirstOrDefaultAsync(t => t.Token == refreshToken);

        if (token == null || !token.IsActive)
            return false;

        token.RevokedAt = DateTime.UtcNow;
        token.RevokedByIp = ipAddress;
        token.RevokedReason = "Revoked by user logout";

        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Lấy thông tin user theo ID
    /// </summary>
    public async Task<UserDto?> GetUserByIdAsync(Guid userId)
    {
        var user = await _context.Set<User>()
            .FirstOrDefaultAsync(u => u.Id == userId);

        return user == null ? null : MapToUserDto(user);
    }

    // ============ PRIVATE METHODS ============

    /// <summary>
    /// Verify Google ID Token với Google API
    /// </summary>
    private async Task<GoogleUserInfo?> VerifyGoogleToken(string idToken)
    {
        try
        {
            // Gọi Google API để verify token
            var response = await _httpClient.GetAsync(
                $"https://oauth2.googleapis.com/tokeninfo?id_token={idToken}");

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();

            // Verify audience (client ID)
            var aud = json.GetProperty("aud").GetString();
            if (aud != _googleSettings.ClientId)
                return null;

            return new GoogleUserInfo(
                Id: json.GetProperty("sub").GetString()!,
                Email: json.GetProperty("email").GetString()!,
                Name: json.GetProperty("name").GetString()!,
                Picture: json.TryGetProperty("picture", out var pic) ? pic.GetString() : null
            );
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Revoke tất cả tokens của user
    /// </summary>
    private async Task RevokeAllTokensForUser(Guid userId, string? ipAddress, string reason)
    {
        var tokens = await _context.Set<RefreshToken>()
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
            token.RevokedByIp = ipAddress;
            token.RevokedReason = reason;
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Map User entity sang UserDto
    /// </summary>
    private static UserDto MapToUserDto(User user)
    {
        return new UserDto(
            user.Id,
            user.Email,
            user.FullName,
            user.AvatarUrl,
            user.Role,
            user.Provider
        );
    }
}
