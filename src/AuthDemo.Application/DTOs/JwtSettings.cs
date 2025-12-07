namespace AuthDemo.Application.DTOs;

/// <summary>
/// Cấu hình JWT từ appsettings.json
/// </summary>
public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    /// <summary>
    /// Secret key để ký JWT (ít nhất 32 ký tự)
    /// </summary>
    public string SecretKey { get; set; } = null!;

    /// <summary>
    /// Issuer - Ai phát hành token
    /// </summary>
    public string Issuer { get; set; } = null!;

    /// <summary>
    /// Audience - Token dành cho ai
    /// </summary>
    public string Audience { get; set; } = null!;

    /// <summary>
    /// Thời hạn Access Token (phút)
    /// </summary>
    public int AccessTokenExpiryMinutes { get; set; } = 15;

    /// <summary>
    /// Thời hạn Refresh Token (ngày)
    /// </summary>
    public int RefreshTokenExpiryDays { get; set; } = 7;
}

/// <summary>
/// Cấu hình Google OAuth từ appsettings.json
/// </summary>
public class GoogleSettings
{
    public const string SectionName = "GoogleSettings";

    public string ClientId { get; set; } = null!;
    public string ClientSecret { get; set; } = null!;
}
