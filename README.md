# Auth Demo - OAuth2 Authentication với .NET 8

Project thực hành OAuth2 Authentication với:
- JWT Access Token + Refresh Token
- HttpOnly Cookie cho Refresh Token
- Google OAuth Login
- Clean Architecture

---

## Cấu trúc Project

```
AuthDemo/
├── src/
│   ├── AuthDemo.Domain/         # Entities
│   │   └── Entities/
│   │       ├── User.cs
│   │       └── RefreshToken.cs
│   │
│   ├── AuthDemo.Application/    # Business Logic
│   │   ├── DTOs/
│   │   ├── Interfaces/
│   │   └── Services/
│   │       ├── TokenService.cs
│   │       └── AuthService.cs
│   │
│   ├── AuthDemo.Infrastructure/ # Database
│   │   └── Data/
│   │       └── AppDbContext.cs
│   │
│   └── AuthDemo.Api/            # Controllers
│       ├── Controllers/
│       │   └── AuthController.cs
│       ├── Program.cs
│       └── appsettings.json
│
└── AuthDemo.sln
```

---

## Cách chạy project

### 1. Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (LocalDB đi kèm Visual Studio, hoặc SQL Server Express)

### 2. Clone và Restore

```bash
cd D:\Core\Ffmpeg\AuthDemo

# Restore packages
dotnet restore
```

### 3. Database Migration

```bash
# Tạo migration
cd src/AuthDemo.Api
dotnet ef migrations add InitialCreate --project ../AuthDemo.Infrastructure

# Apply migration
dotnet ef database update
```

**Hoặc** database sẽ tự động migrate khi chạy app (đã config trong Program.cs)

### 4. Chạy API

```bash
cd src/AuthDemo.Api
dotnet run
```

Hoặc chạy với hot reload:
```bash
dotnet watch run
```

### 5. Truy cập Swagger

Mở browser: http://localhost:5000

---

## API Endpoints

| Method | Endpoint | Mô tả | Auth |
|--------|----------|-------|------|
| POST | `/api/auth/register` | Đăng ký tài khoản | No |
| POST | `/api/auth/login` | Đăng nhập | No |
| POST | `/api/auth/google` | Đăng nhập bằng Google | No |
| POST | `/api/auth/refresh` | Làm mới Access Token | No (dùng cookie) |
| POST | `/api/auth/logout` | Đăng xuất | Yes |
| GET | `/api/auth/me` | Lấy thông tin user | Yes |
| GET | `/api/auth/admin/test` | Test Admin role | Yes (Admin only) |

---

## Test với Swagger

### 1. Register

```json
POST /api/auth/register
{
  "email": "test@example.com",
  "password": "Test@123",
  "confirmPassword": "Test@123",
  "fullName": "Test User"
}
```

### 2. Login

```json
POST /api/auth/login
{
  "email": "test@example.com",
  "password": "Test@123"
}
```

Response:
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAt": "2024-01-01T12:15:00Z",
  "user": {
    "id": "xxx",
    "email": "test@example.com",
    "fullName": "Test User",
    "role": "User",
    "provider": "Local"
  }
}
```

### 3. Sử dụng Access Token

Click nút **Authorize** trong Swagger, paste Access Token.

Hoặc thêm header:
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### 4. Refresh Token

Gọi `/api/auth/refresh` - token được đọc tự động từ cookie.

### 5. Admin Account (Seed data)

```
Email: admin@demo.com
Password: Admin@123
```

---

## Cấu hình Google OAuth (Optional)

### 1. Tạo Google OAuth Credentials

1. Vào [Google Cloud Console](https://console.cloud.google.com/)
2. Tạo project mới hoặc chọn project có sẵn
3. Vào **APIs & Services** → **Credentials**
4. Click **Create Credentials** → **OAuth 2.0 Client IDs**
5. Application type: **Web application**
6. Authorized JavaScript origins: `http://localhost:3000`
7. Authorized redirect URIs: `http://localhost:3000/auth/google/callback`
8. Copy **Client ID** và **Client Secret**

### 2. Cập nhật appsettings.json

```json
{
  "GoogleSettings": {
    "ClientId": "YOUR_CLIENT_ID.apps.googleusercontent.com",
    "ClientSecret": "YOUR_CLIENT_SECRET"
  }
}
```

### 3. Frontend gửi Google ID Token

Frontend cần dùng Google Sign-In SDK để lấy ID Token, rồi gửi lên API:

```json
POST /api/auth/google
{
  "idToken": "eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

---

## Flow Authentication

```
┌──────────┐                              ┌──────────┐
│ Frontend │                              │ Backend  │
└────┬─────┘                              └────┬─────┘
     │                                         │
     │ 1. POST /api/auth/login                 │
     │    { email, password }                  │
     │────────────────────────────────────────▶│
     │                                         │
     │ 2. Response:                            │
     │    Body: { accessToken, user }          │
     │    Set-Cookie: refreshToken (HttpOnly)  │
     │◀────────────────────────────────────────│
     │                                         │
     │ 3. Lưu accessToken vào memory           │
     │                                         │
     │ 4. GET /api/auth/me                     │
     │    Header: Authorization: Bearer xxx    │
     │────────────────────────────────────────▶│
     │                                         │
     │ 5. Response: { user info }              │
     │◀────────────────────────────────────────│
     │                                         │
     │   ... accessToken hết hạn ...           │
     │                                         │
     │ 6. POST /api/auth/refresh               │
     │    Cookie: refreshToken (tự động)       │
     │────────────────────────────────────────▶│
     │                                         │
     │ 7. Response:                            │
     │    Body: { accessToken MỚI }            │
     │    Set-Cookie: refreshToken MỚI         │
     │◀────────────────────────────────────────│
```

---

## Security Features

### 1. JWT Access Token
- Thời hạn ngắn (15 phút)
- Chứa claims: userId, email, role
- Signed với HMAC-SHA256

### 2. Refresh Token
- Thời hạn dài (7 ngày)
- Lưu trong HttpOnly Cookie (chống XSS)
- SameSite=Strict (chống CSRF)
- Token Rotation (mỗi lần refresh tạo token mới)

### 3. Bảo vệ khỏi Token Reuse
- Khi phát hiện token đã bị revoke được dùng lại
- → Revoke TẤT CẢ tokens của user
- → Ngăn chặn session hijacking

---

## Học từ project này

### Concepts cần hiểu:

1. **JWT Structure**: Header, Payload, Signature
2. **Access Token vs Refresh Token**: Tại sao cần cả 2?
3. **HttpOnly Cookie**: Chống XSS như thế nào?
4. **SameSite Cookie**: Chống CSRF như thế nào?
5. **Token Rotation**: Tại sao cần rotate refresh token?
6. **OAuth2 Flow**: Authorization Code flow hoạt động thế nào?

### Files quan trọng cần đọc:

1. `TokenService.cs` - Cách tạo JWT
2. `AuthService.cs` - Business logic authentication
3. `AuthController.cs` - API endpoints và cookie handling
4. `Program.cs` - JWT configuration

---

## Bài tập mở rộng

- [ ] Thêm Email Verification khi đăng ký
- [ ] Thêm Forgot Password flow
- [ ] Implement Rate Limiting cho login endpoint
- [ ] Thêm 2FA (Two-Factor Authentication)
- [ ] Implement Token Blacklist với Redis
- [ ] Thêm Audit Log cho authentication events

---

## Troubleshooting

### Lỗi: "Unable to resolve service for type 'DbContext'"
→ Check `DependencyInjection.cs` đã đăng ký đúng chưa

### Lỗi: "The certificate is not valid"
→ Chạy: `dotnet dev-certs https --trust`

### Lỗi: "CORS policy"
→ Check `Program.cs` đã cấu hình CORS với `AllowCredentials()`

### Lỗi: "401 Unauthorized"
→ Check token đã hết hạn chưa, hoặc secret key có khớp không

---

*Happy Learning!*
