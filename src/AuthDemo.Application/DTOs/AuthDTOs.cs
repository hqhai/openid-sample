namespace AuthDemo.Application.DTOs;

// ============ REQUEST DTOs ============

/// <summary>
/// Request đăng nhập bằng email/password
/// </summary>
public record LoginRequest(
    string Email,
    string Password
);

/// <summary>
/// Request đăng ký tài khoản mới
/// </summary>
public record RegisterRequest(
    string Email,
    string Password,
    string ConfirmPassword,
    string FullName
);

/// <summary>
/// Request đăng nhập bằng Google (gửi từ FE sau khi có Google token)
/// </summary>
public record GoogleLoginRequest(
    string IdToken
);

// ============ RESPONSE DTOs ============

/// <summary>
/// Response trả về sau khi login/register thành công
/// </summary>
public record TokenResponse(
    string AccessToken,
    DateTime ExpiresAt,
    UserDto User
);

/// <summary>
/// Thông tin user trả về cho client
/// </summary>
public record UserDto(
    Guid Id,
    string Email,
    string FullName,
    string? AvatarUrl,
    string Role,
    string Provider
);

// ============ INTERNAL DTOs ============

/// <summary>
/// Kết quả xử lý authentication (internal use)
/// </summary>
public class AuthResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? AccessToken { get; set; }
    public DateTime? AccessTokenExpires { get; set; }
    public string? RefreshToken { get; set; }
    public UserDto? User { get; set; }

    public static AuthResult Failed(string error) => new() { Success = false, Error = error };

    public static AuthResult Succeeded(string accessToken, DateTime expires, string refreshToken, UserDto user) => new()
    {
        Success = true,
        AccessToken = accessToken,
        AccessTokenExpires = expires,
        RefreshToken = refreshToken,
        User = user
    };
}

/// <summary>
/// Thông tin từ Google sau khi verify ID token
/// </summary>
public record GoogleUserInfo(
    string Id,
    string Email,
    string Name,
    string? Picture
);
