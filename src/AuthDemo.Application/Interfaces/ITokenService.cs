using AuthDemo.Domain.Entities;

namespace AuthDemo.Application.Interfaces;

/// <summary>
/// Service xử lý tạo và validate JWT tokens
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Tạo Access Token (JWT) từ thông tin user
    /// </summary>
    string GenerateAccessToken(User user);

    /// <summary>
    /// Tạo Refresh Token (random string)
    /// </summary>
    RefreshToken GenerateRefreshToken(string? ipAddress = null);

    /// <summary>
    /// Lấy thời điểm hết hạn của Access Token
    /// </summary>
    DateTime GetAccessTokenExpiry();
}
