# Hướng dẫn cấu hình Google OAuth2

## Bước 1: Tạo Google Cloud Project

1. Truy cập [Google Cloud Console](https://console.cloud.google.com/)
2. Click **Select a project** → **New Project**
3. Đặt tên: `AuthDemo` → **Create**

## Bước 2: Enable OAuth consent screen

1. Vào **APIs & Services** → **OAuth consent screen**
2. Chọn **External** → **Create**
3. Điền thông tin:
   - App name: `Auth Demo`
   - User support email: (email của bạn)
   - Developer contact: (email của bạn)
4. Click **Save and Continue**
5. Scopes: Add `email`, `profile`, `openid` → **Save and Continue**
6. Test users: Add email của bạn → **Save and Continue**

## Bước 3: Tạo OAuth 2.0 Credentials

1. Vào **APIs & Services** → **Credentials**
2. Click **Create Credentials** → **OAuth 2.0 Client IDs**
3. Application type: **Web application**
4. Name: `Auth Demo Web`
5. **Authorized JavaScript origins**:
   ```
   http://localhost:3000
   http://localhost:5173
   http://localhost:5000
   ```
6. **Authorized redirect URIs**:
   ```
   http://localhost:3000/auth/google/callback
   http://localhost:5173/auth/google/callback
   ```
7. Click **Create**
8. Copy **Client ID** và **Client Secret**

## Bước 4: Cập nhật appsettings.json

```json
{
  "GoogleSettings": {
    "ClientId": "123456789-xxxxxxxxxx.apps.googleusercontent.com",
    "ClientSecret": "GOCSPX-xxxxxxxxxxxxxxxx"
  }
}
```

## Bước 5: Test với Frontend

### Option A: Dùng Google Sign-In Button (Recommended)

```html
<!-- index.html -->
<script src="https://accounts.google.com/gsi/client" async defer></script>

<div id="g_id_onload"
     data-client_id="YOUR_CLIENT_ID.apps.googleusercontent.com"
     data-callback="handleGoogleLogin">
</div>
<div class="g_id_signin" data-type="standard"></div>

<script>
function handleGoogleLogin(response) {
  // response.credential chính là ID Token
  fetch('http://localhost:5000/api/auth/google', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify({ idToken: response.credential })
  })
  .then(res => res.json())
  .then(data => {
    console.log('Login success:', data);
    // Lưu accessToken vào memory
    // Redirect to dashboard
  });
}
</script>
```

### Option B: Dùng @react-oauth/google (React)

```bash
npm install @react-oauth/google
```

```tsx
// App.tsx
import { GoogleOAuthProvider, GoogleLogin } from '@react-oauth/google';

function App() {
  return (
    <GoogleOAuthProvider clientId="YOUR_CLIENT_ID.apps.googleusercontent.com">
      <GoogleLogin
        onSuccess={(response) => {
          // response.credential là ID Token
          fetch('http://localhost:5000/api/auth/google', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'include',
            body: JSON.stringify({ idToken: response.credential })
          })
          .then(res => res.json())
          .then(data => console.log(data));
        }}
        onError={() => console.log('Login Failed')}
      />
    </GoogleOAuthProvider>
  );
}
```

### Option C: Test nhanh với curl (Cần có ID Token)

```bash
# Bạn cần lấy ID Token từ Google Sign-In trước
curl -X POST http://localhost:5000/api/auth/google \
  -H "Content-Type: application/json" \
  -d '{"idToken": "eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9..."}'
```

## Flow hoạt động

```
┌──────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│  User    │     │ Frontend │     │ Backend  │     │  Google  │
└────┬─────┘     └────┬─────┘     └────┬─────┘     └────┬─────┘
     │                │                │                │
     │ 1. Click       │                │                │
     │ "Login Google" │                │                │
     │───────────────▶│                │                │
     │                │                │                │
     │                │ 2. Mở popup    │                │
     │                │   Google login │                │
     │◀───────────────│                │                │
     │                │                │                │
     │ 3. Login với   │                │                │
     │    Google      │                │                │
     │────────────────────────────────────────────────▶│
     │                │                │                │
     │ 4. Đồng ý      │                │                │
     │    chia sẻ     │                │                │
     │◀────────────────────────────────────────────────│
     │                │                │                │
     │                │ 5. Nhận ID     │                │
     │                │    Token       │                │
     │                │◀────────────────────────────────│
     │                │                │                │
     │                │ 6. POST        │                │
     │                │ /api/auth/google               │
     │                │ {idToken: xxx} │                │
     │                │───────────────▶│                │
     │                │                │                │
     │                │                │ 7. Verify      │
     │                │                │    token       │
     │                │                │───────────────▶│
     │                │                │                │
     │                │                │ 8. Token valid │
     │                │                │    + user info │
     │                │                │◀───────────────│
     │                │                │                │
     │                │                │ 9. Tạo/tìm     │
     │                │                │    user        │
     │                │                │                │
     │                │ 10. JWT        │                │
     │                │     + Cookie   │                │
     │                │◀───────────────│                │
     │                │                │                │
     │ 11. Logged in! │                │                │
     │◀───────────────│                │                │
```

## Lưu ý quan trọng

1. **ID Token vs Access Token**:
   - Google trả về **ID Token** (chứa user info)
   - Backend verify ID Token, KHÔNG dùng để gọi Google APIs

2. **Security**:
   - Luôn verify ID Token ở backend
   - Check `aud` (audience) phải match Client ID của bạn
   - Không trust ID Token từ client mà không verify

3. **User linking**:
   - Nếu user đã đăng ký bằng email/password
   - Khi login Google với cùng email → link account
   - Provider sẽ chuyển từ "Local" sang "Google"
