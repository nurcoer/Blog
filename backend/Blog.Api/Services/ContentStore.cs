using System.IO.Compression;
using System.Text;

namespace Blog.Api.Services;

/// <summary>Yüklenen oyun/proje paketlerini ve kapak görsellerini diskte tutar.</summary>
public class ContentStore
{
    private const long MaxExtractedBytes = 1024L * 1024 * 1024;
    private const int MaxFiles = 10_000;
    private static readonly string[] CoverTypes = [".png", ".jpg", ".jpeg", ".webp", ".gif"];

    // Paketler yalıtılmış (sandbox) çalıştığı için tarayıcı localStorage erişimini reddeder ve kayıt
    // tutan oyunlar çöker. Bu parça bir karşılık sağlar: eski kaydı görüntüleyicinin adrese eklediği
    // "#blog=..." kısmından okuyup siler, değişiklikleri görüntüleyiciye mesajla bildirir.
    private const string StorageShim =
        "<script>(function(){var saved={},h=location.hash;if(h.indexOf('#blog=')===0){try{saved=JSON.parse(decodeURIComponent(h.slice(6)))||{}}catch(e){}try{history.replaceState(null,'',location.pathname+location.search)}catch(e){}}" +
        "['localStorage','sessionStorage'].forEach(function(n){try{window[n].length}catch(e){" +
        "var keep=n==='localStorage',s;function sync(){if(keep&&parent!==window)parent.postMessage({blogSave:Object.assign({},s)},'*')}" +
        "var p={getItem:function(k){return Object.prototype.hasOwnProperty.call(this,k)?this[k]:null}," +
        "setItem:function(k,v){this[k]=String(v);sync()},removeItem:function(k){delete this[k];sync()}," +
        "clear:function(){for(var k of Object.keys(this))delete this[k];sync()},key:function(i){return Object.keys(this)[i]||null}};" +
        "Object.defineProperty(p,'length',{get:function(){return Object.keys(this).length}});" +
        "s=Object.create(p);if(keep)Object.keys(saved).forEach(function(k){s[k]=String(saved[k])});" +
        "Object.defineProperty(window,n,{value:s,configurable:true})}})})();</script>";
    public string Root { get; }

    public ContentStore(IWebHostEnvironment env, IConfiguration config)
    {
        Root = Path.GetFullPath(config["Content:Path"] ?? Path.Combine(env.ContentRootPath, "App_Data", "content"));
        Directory.CreateDirectory(Root);
    }

    /// <summary>.html ya da .zip kaydeder, açılış sayfasının adresini döndürür.</summary>
    public async Task<string> SavePackageAsync(string fileName, Stream content, CancellationToken ct = default)
    {
        var relative = $"packages/{Guid.NewGuid():N}";
        var folder = Path.GetFullPath(Path.Combine(Root, relative));
        Directory.CreateDirectory(folder);
        try
        {
            switch (Path.GetExtension(fileName).ToLowerInvariant())
            {
                case ".html" or ".htm":
                    await using (var file = File.Create(Path.Combine(folder, "index.html")))
                        await content.CopyToAsync(file, ct);
                    break;
                case ".zip":
                    await ExtractAsync(content, folder, ct);
                    break;
                default:
                    throw new UserInputException("Yalnızca .html ya da .zip dosyası yükleyebilirsiniz.");
            }
            return Finish(folder, relative);
        }
        catch
        {
            Directory.Delete(folder, true);
            throw;
        }
    }

    /// <summary>Uygulamayla gelen örnek paketi kopyalar.</summary>
    public string ImportFolder(string source)
    {
        var relative = $"packages/{Guid.NewGuid():N}";
        var folder = Path.GetFullPath(Path.Combine(Root, relative));
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        return Finish(folder, relative);
    }
    public async Task<string> SaveCoverAsync(string fileName, Stream content, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!CoverTypes.Contains(ext))
            throw new UserInputException("Kapak görseli PNG, JPG, WEBP ya da GIF olmalı.");
        var relative = $"covers/{Guid.NewGuid():N}{ext}";
        Directory.CreateDirectory(Path.Combine(Root, "covers"));
        await using var file = File.Create(Path.Combine(Root, relative));
        await content.CopyToAsync(file, ct);
        return "/content/" + relative;
    }

    public async Task<string> SaveCvAsync(Stream content, CancellationToken ct = default)
    {
        var header = new byte[5];
        if (await content.ReadAtLeastAsync(header, 5, false, ct) < 5 || !header.AsSpan().SequenceEqual("%PDF-"u8))
            throw new UserInputException("CV dosyası PDF olmalı.");
        var relative = $"cv/{Guid.NewGuid():N}.pdf";
        Directory.CreateDirectory(Path.Combine(Root, "cv"));
        await using var file = File.Create(Path.Combine(Root, relative));
        await file.WriteAsync(header, ct);
        await content.CopyToAsync(file, ct);
        return "/content/" + relative;
    }

    /// <summary>Adres bu depoya aitse dosyalarını siler; dış adreslere dokunmaz.</summary>
    public void Delete(string? url)
    {
        var parts = url?.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is not ["content", "packages" or "covers" or "cv", _, ..]) return;
        var target = Path.GetFullPath(Path.Combine(Root, parts[1], parts[2]));
        if (!target.StartsWith(Path.Combine(Root, parts[1]) + Path.DirectorySeparatorChar)) return;
        try
        {
            if (Directory.Exists(target)) Directory.Delete(target, true);
            else if (File.Exists(target)) File.Delete(target);
        }
        catch (IOException) { /* Dosya o an okunuyor olabilir; geride kalması zararsız. */ }
    }

    private static async Task ExtractAsync(Stream content, string folder, CancellationToken ct)
    {
        try
        {
            using var zip = new ZipArchive(content, ZipArchiveMode.Read);
            if (zip.Entries.Count > MaxFiles || zip.Entries.Sum(e => e.Length) > MaxExtractedBytes)
                throw new UserInputException("Arşiv çok büyük. Açılmış hali en fazla 1 GB olabilir.");

            foreach (var entry in zip.Entries)
            {
                if (entry.Name == "") continue;
                var target = Path.GetFullPath(Path.Combine(folder, entry.FullName.Replace('\\', '/')));
                if (!target.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new UserInputException("Arşivde geçersiz bir dosya yolu var.");
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                await using var source = entry.Open();
                await using var file = File.Create(target);
                await source.CopyToAsync(file, ct);
            }
        }
        catch (InvalidDataException)
        {
            throw new UserInputException("Zip dosyası okunamadı. Dosya bozuk olabilir.");
        }
    }

    private static string Finish(string folder, string relative)
    {
        // Paket çoğu zaman bir üst klasörle sıkıştırılır; köke en yakın index.html açılış sayfasıdır.
        var index = Directory.EnumerateFiles(folder, "index.html", SearchOption.AllDirectories)
            .MinBy(p => p.Count(c => c == Path.DirectorySeparatorChar))
            ?? throw new UserInputException("Arşivde index.html bulunamadı. Oyunun derlenmiş web sürümünü yükleyin.");

        foreach (var html in Directory.EnumerateFiles(folder, "*.htm*", SearchOption.AllDirectories))
            AddShim(html);

        var path = Path.GetRelativePath(folder, index).Split(Path.DirectorySeparatorChar).Select(Uri.EscapeDataString);
        return $"/content/{relative}/{string.Join('/', path)}";
    }

    private static void AddShim(string path)
    {
        // Latin1 her baytı aynen korur; dosyanın gerçek kodlaması ne olursa olsun bozulmaz.
        var html = File.ReadAllText(path, Encoding.Latin1);
        var head = html.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
        while (head >= 0 && head + 5 < html.Length && char.IsLetter(html[head + 5]))
            head = html.IndexOf("<head", head + 5, StringComparison.OrdinalIgnoreCase);
        var at = head < 0 ? -1 : html.IndexOf('>', head);
        if (at < 0)
        {
            var doctype = html.IndexOf("<!doctype", StringComparison.OrdinalIgnoreCase);
            at = doctype < 0 ? -1 : html.IndexOf('>', doctype);
        }
        File.WriteAllText(path, html.Insert(at + 1, StorageShim), Encoding.Latin1);
    }
}