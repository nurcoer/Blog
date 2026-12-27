using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using NurBlog.Api.Data;
using NurBlog.Api.Services;

const long maxUpload = 300L * 1024 * 1024;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = maxUpload);
services.Configure<IISServerOptions>(o => o.MaxRequestBodySize = maxUpload);
services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxUpload);

services.AddDbContext<BlogDb>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
services.AddSingleton<ContentStore>();
services.AddScoped<AuthService>();
services.AddScoped<EntryService>();
services.AddScoped<ProfileService>();
services.AddControllers(o => o.Filters.Add<UserInputExceptionFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "nurblog";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.ExpireTimeSpan = TimeSpan.FromDays(7);
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
});
services.AddAuthorization();
services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "?",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 8, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
await Seeder.RunAsync(app);

app.UseContentFiles();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting(); // Dosyalardan sonra gelmeli; yoksa aşağıdaki /content yolu dosyaların önüne geçer.
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.Map("/api/{**rest}", () => Results.NotFound());
app.Map("/content/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html"); // Yayında Angular çıktısı wwwroot içinden sunulur.

app.Run();

static class ContentFiles
{
    /// <summary>Yüklenen paketleri, blogun oturumuna erişemeyecekleri yalıtılmış bir kökende sunar.</summary>
    public static void UseContentFiles(this WebApplication app)
    {
        var types = new FileExtensionContentTypeProvider();
        app.UseStaticFiles(new StaticFileOptions
        {
            RequestPath = "/content",
            FileProvider = new PhysicalFileProvider(app.Services.GetRequiredService<ContentStore>().Root),
            ServeUnknownFileTypes = true,
            DefaultContentType = "application/octet-stream",
            OnPrepareResponse = c =>
            {
                var h = c.Context.Response.Headers;
                h.ContentSecurityPolicy = "sandbox allow-scripts allow-forms allow-modals allow-popups allow-pointer-lock allow-downloads";
                h.AccessControlAllowOrigin = "*"; // Yalıtılmış sayfa kendi dosyalarını da "yabancı" kökenden ister.
                h.XContentTypeOptions = "nosniff";
                h.CacheControl = "public,max-age=31536000,immutable"; // Her yükleme yeni bir klasöre gider.

                // Unity gibi araçlar dosyaları önceden sıkıştırır (oyun.wasm.br, oyun.js.gz).
                var ext = Path.GetExtension(c.File.Name);
                if (ext is not (".br" or ".gz")) return;
                h.ContentEncoding = ext == ".br" ? "br" : "gzip";
                h.ContentType = types.TryGetContentType(Path.GetFileNameWithoutExtension(c.File.Name), out var type)
                    ? type : "application/octet-stream";
            },
        });
    }
}