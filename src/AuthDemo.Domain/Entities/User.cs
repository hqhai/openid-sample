namespace AuthDemo.Domain.Entities;

/// <summary>
/// User entity - Người dùng trong hệ thống
/// </summary>
public class User
{
    public Guid Id { get; set; }

    /// <summary>
    /// Email đăng nhập (unique)
    /// </summary>
    public string Email { get; set; } = null!;

    /// <summary>
    /// Password đã hash (null nếu đăng nhập bằng OAuth)
    /// </summary>
    public string? PasswordHash { get; set; }

    /// <summary>
    /// Tên hiển thị
    /// </summary>
    public string FullName { get; set; } = null!;

    /// <summary>
    /// Avatar URL (từ Google hoặc upload)
    /// </summary>
    public string? AvatarUrl { get; set; }

    /// <summary>
    /// Role: User, Admin
    /// </summary>
    public string Role { get; set; } = "User";

    /// <summary>
    /// OAuth Provider: Local, Google, Facebook...
    /// </summary>
    public string Provider { get; set; } = "Local";

    /// <summary>
    /// OAuth Provider ID (Google ID, Facebook ID...)
    /// </summary>
    public string? ProviderId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation property
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
