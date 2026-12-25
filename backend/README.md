# Esraa.Api

ASP.NET Core 10 esraa API (EF Core + SQLite, JWT + BCrypt, Scalar).

## تشغيل على Visual Studio Community
1. افتح `Esraa.Api.slnx`. الحزم بتنزل لحالها (Restore) أول ما تبني.
2. من Package Manager Console (أو Terminal) داخل مجلد `Esraa.Api`:
   `dotnet ef migrations add Initial` ثم `dotnet ef database update`
   (إذا ما عندك الأداة: `dotnet tool install --global dotnet-ef`)
3. شغّل بوضع Development. التوثيق: `/scalar/v1`.
4. أدمن للتجربة (بوضع Development فقط): `admin` / `Admin#12345`، من `appsettings.Development.json`.

## الميزات الجديدة
- هاشتاغات: `GET /api/tags/trending`, `GET /api/tags/{tag}/posts`
- إشارات `@user` بالبوستات والكومنتات
- إشعارات: like / comment / follow / mention، `GET /api/notifications`, `unread-count`, `{id}/read`, `read-all`
- محفوظات: `POST|DELETE /api/posts/{id}/bookmark`, `GET /api/bookmarks`
- `GET /api/users/{id}/followers|following`, `GET /api/users/suggestions`
- إدارة: `POST|DELETE /api/admin/users/{id}/ban`, `DELETE /api/admin/posts/{id}`
- Rate limiting، و`POST /api/auth/change-password`
- مفتاح JWT انشال من `appsettings.json`: للإنتاج حطه بمتغير بيئة `JwtSettings__Key` (32 حرف على الأقل).
