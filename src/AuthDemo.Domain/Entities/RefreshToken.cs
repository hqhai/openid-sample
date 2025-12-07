namespace AuthDemo.Domain.Entities;

/// <summary>
/// Refresh Token entity - Lưu trữ refresh token để làm mới access token
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }

    /// <summary>
    /// Token string (random 64 bytes, base64 encoded)
    /// </summary>
    public string Token { get; set; } = null!;

    /// <summary>
    /// Thời điểm hết hạn
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Thời điểm tạo
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// IP address khi tạo token
    /// </summary>
    public string? CreatedByIp { get; set; }

    /// <summary>
    /// Thời điểm bị thu hồi (null = chưa bị thu hồi)
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// IP address khi thu hồi
    /// </summary>
    public string? RevokedByIp { get; set; }

    /// <summary>
    /// Token mới thay thế token này (rotation)
    /// </summary>
    public string? ReplacedByToken { get; set; }

    /// <summary>
    /// Lý do thu hồi
    /// </summary>
    public string? RevokedReason { get; set; }

    // Computed properties
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt != null;
    public bool IsActive => !IsExpired && !IsRevoked;

    // Foreign key
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}
