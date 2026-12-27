# Blog

Oyun, proje ve yazıların zaman çizelgesinde yayınlandığı blog.

- `backend/Blog.Api`: C# / .NET 10, EF Core, SQL Server. MVC yapısında: `Controllers` istekleri karşılar, `Services` iş kurallarını, `Models` verileri tutar
- `frontend`: Angular 22, MVC'nin View katmanı

## Çalıştırma

`baslat.cmd` dosyasına çift tıklayın. Site http://localhost:4200 adresinde açılır. Veritabanı (LocalDB, `Blog`) ilk açılışta oluşur.

İlk iş olarak http://localhost:4200/yonetim adresinde yönetici parolanızı belirleyin.

## Yayına alma

`yayinla.cmd` her şeyi `yayin` klasörüne derler. Sunucuda .NET 10 (ASP.NET Core) ve SQL Server gerekir. Ortam değişkenleri:

| Ad | Açıklama |
| --- | --- |
| `ConnectionStrings__Default` | SQL Server bağlantısı |
| `Admin__Password` | İlk yönetici parolası, en az 10 karakter. Yalnızca parola hiç belirlenmemişse kullanılır |
| `Content__Path` | Yüklenen dosyaların klasörü. `yayin` dışında kalıcı bir yer seçin ve yedekleyin |
| `SeedSamples` | `false` ise örnek kayıtlar eklenmez |

Uygulamayı `yayin` klasörünün içinden `dotnet Blog.Api.dll` ile ya da IIS üzerinden, HTTPS arkasında çalıştırın.

## Bilinmesi gerekenler

- Yüklenen oyunlar güvenlik için yalıtılmış çalışır, blogun oturumuna erişemez. Oyunların `localStorage` kayıtlarını (skor, ilerleme) görüntüleyici ziyaretçinin tarayıcısında oyun başına ayrı saklar.
- Model değişince: `dotnet ef migrations add Ad -p backend/Blog.Api -o Data/Migrations`
- Örnek içerik `backend/Blog.Api/Seed` klasöründedir ve yalnızca veritabanı ilk oluştuğunda yüklenir. Firma, okul, kurs ve etkinlik kayıtları kurgudur.
