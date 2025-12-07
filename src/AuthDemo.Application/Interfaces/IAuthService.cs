using AuthDemo.Application.DTOs;

namespace AuthDemo.Application.Interfaces;

/// <summary>
/// Service xử lý authentication business logic
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Đăng ký tài khoản mới
    /// </summary>
    Task<AuthResult> RegisterAsync(RegisterRequest request, string? ipAddress = null);

    /// <summary>
    /// Đăng nhập bằng email/password
    /// </summary>
    Task<AuthResult> LoginAsync(LoginRequest request, string? ipAddress = null);

    /// <summary>
    /// Đăng nhập bằng Google OAuth
    /// </summary>
    Task<AuthResult> GoogleLoginAsync(string idToken, string? ipAddress = null);

    /// <summary>
    /// Làm mới Access Token bằng Refresh Token
    /// </summary>
    Task<AuthResult> RefreshTokenAsync(string refreshToken, string? ipAddress = null);

    /// <summary>
    /// Thu hồi Refresh Token (logout)
    /// </summary>
    Task<bool> RevokeTokenAsync(string refreshToken, string? ipAddress = null);

    /// <summary>
    /// Lấy thông tin user theo ID
    /// </summary>
    Task<UserDto?> GetUserByIdAsync(Guid userId);
}
