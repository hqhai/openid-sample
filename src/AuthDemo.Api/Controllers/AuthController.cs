using AuthDemo.Application.DTOs;
using AuthDemo.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuthDemo.Api.Controllers;

/// <summary>
/// Authentication Controller
/// Xử lý Register, Login, Google OAuth, Refresh Token, Logout
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Đăng ký tài khoản mới
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request, GetIpAddress());

        if (!result.Success)
            return BadRequest(new { error = result.Error });

        // Set refresh token vào HttpOnly Cookie
        SetRefreshTokenCookie(result.RefreshToken!);

        return Ok(new TokenResponse(
            result.AccessToken!,
            result.AccessTokenExpires!.Value,
            result.User!
        ));
    }

    /// <summary>
    /// Đăng nhập bằng email/password
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request, GetIpAddress());

        if (!result.Success)
            return Unauthorized(new { error = result.Error });

        SetRefreshTokenCookie(result.RefreshToken!);

        return Ok(new TokenResponse(
            result.AccessToken!,
            result.AccessTokenExpires!.Value,
            result.User!
        ));
    }

    /// <summary>
    /// Đăng nhập bằng Google OAuth
    /// Frontend gửi ID Token từ Google
    /// </summary>
    [HttpPost("google")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request)
    {
        var result = await _authService.GoogleLoginAsync(request.IdToken, GetIpAddress());

        if (!result.Success)
            return Unauthorized(new { error = result.Error });

        SetRefreshTokenCookie(result.RefreshToken!);

        return Ok(new TokenResponse(
            result.AccessToken!,
            result.AccessTokenExpires!.Value,
            result.User!
        ));
    }

    /// <summary>
    /// Làm mới Access Token bằng Refresh Token (từ cookie)
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken()
    {
        // Đọc refresh token từ HttpOnly Cookie
        var refreshToken = Request.Cookies["refreshToken"];

        if (string.IsNullOrEmpty(refreshToken))
            return Unauthorized(new { error = "Không tìm thấy refresh token" });

        var result = await _authService.RefreshTokenAsync(refreshToken, GetIpAddress());

        if (!result.Success)
        {
            // Xóa cookie nếu token không hợp lệ
            DeleteRefreshTokenCookie();
            return Unauthorized(new { error = result.Error });
        }

        SetRefreshTokenCookie(result.RefreshToken!);

        return Ok(new TokenResponse(
            result.AccessToken!,
            result.AccessTokenExpires!.Value,
            result.User!
        ));
    }

    /// <summary>
    /// Đăng xuất - Thu hồi refresh token
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = Request.Cookies["refreshToken"];

        if (!string.IsNullOrEmpty(refreshToken))
        {
            await _authService.RevokeTokenAsync(refreshToken, GetIpAddress());
        }

        DeleteRefreshTokenCookie();

        return Ok(new { message = "Đăng xuất thành công" });
    }

    /// <summary>
    /// Lấy thông tin user hiện tại
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var user = await _authService.GetUserByIdAsync(userId);

        if (user == null)
            return Unauthorized();

        return Ok(user);
    }

    /// <summary>
    /// Endpoint chỉ Admin mới truy cập được
    /// </summary>
    [HttpGet("admin/test")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult AdminOnly()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = User.FindFirst(ClaimTypes.Email)?.Value;

        return Ok(new
        {
            message = "Chào mừng Admin!",
            userId,
            email,
            timestamp = DateTime.UtcNow
        });
    }

    // ============ PRIVATE METHODS ============

    /// <summary>
    /// Set refresh token vào HttpOnly Cookie
    /// </summary>
    private void SetRefreshTokenCookie(string token)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,       // JavaScript không đọc được
            Secure = true,         // Chỉ gửi qua HTTPS
            SameSite = SameSiteMode.Strict,  // Chống CSRF
            Expires = DateTime.UtcNow.AddDays(7),
            Path = "/api/auth"     // Chỉ gửi cho auth endpoints
        };

        Response.Cookies.Append("refreshToken", token, cookieOptions);
    }

    /// <summary>
    /// Xóa refresh token cookie
    /// </summary>
    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete("refreshToken", new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth"
        });
    }

    /// <summary>
    /// Lấy IP address của request
    /// </summary>
    private string? GetIpAddress()
    {
        // Nếu có proxy (nginx, load balancer)
        if (Request.Headers.ContainsKey("X-Forwarded-For"))
            return Request.Headers["X-Forwarded-For"].FirstOrDefault();

        return HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString();
    }
}
