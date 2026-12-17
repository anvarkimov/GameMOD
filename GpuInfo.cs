using System.Management;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GameMOD;

/// <summary>Видеокарта ишлаб чиқарувчиси, модели ва расми.</summary>
public sealed class GpuInfo
{
    // PCI subsystem vendor ID → бренд
    private static readonly Dictionary<string, string> Vendors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["10DE"] = "NVIDIA", ["1569"] = "Palit", ["10B0"] = "Gainward", ["1458"] = "Gigabyte",
        ["1462"] = "MSI", ["1043"] = "ASUS", ["3842"] = "EVGA", ["19DA"] = "Zotac", ["196E"] = "PNY",
        ["1B4C"] = "KFA2", ["7377"] = "Colorful", ["1682"] = "XFX", ["1DA2"] = "Sapphire",
        ["148C"] = "PowerColor", ["1849"] = "ASRock", ["1EAE"] = "XFX", ["17AA"] = "Lenovo", ["1028"] = "Dell",
    };

    /// <summary>Расмлар ва кэш сақланадиган папка.</summary>
    public static readonly string DataDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameMOD");

    public string Brand { get; }
    public string Model { get; }          // масалан "GeForce RTX 3080"
    public string ShortModel { get; }     // масалан "RTX 3080"

    public GpuInfo(string lhmName)
    {
        Model = Regex.Replace(lhmName, @"^(NVIDIA|AMD|Intel\(R\))\s+", "", RegexOptions.IgnoreCase).Trim();
        ShortModel = Regex.Replace(Model, @"^(GeForce|Radeon|Arc)\s+", "", RegexOptions.IgnoreCase).Trim();
        Brand = DetectBrand() ?? "";
        Directory.CreateDirectory(DataDir);
    }

    private static string? DetectBrand()
    {
        try
        {
            using var s = new ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController");
            foreach (var o in s.Get())
            {
                var m = Regex.Match(o["PNPDeviceID"]?.ToString() ?? "", @"SUBSYS_[0-9A-F]{4}([0-9A-F]{4})", RegexOptions.IgnoreCase);
                if (m.Success && Vendors.TryGetValue(m.Groups[1].Value, out var brand))
                    return brand;
            }
        }
        catch { }
        return null;
    }

    /// <summary>Ҳозир ишлатиладиган расм файли (ўзингиз қўйгани биринчи), йўқ бўлса null.</summary>
    public static string? ImageFile()
    {
        if (!Directory.Exists(DataDir)) return null;
        return Directory.GetFiles(DataDir, "gpu-custom.*").FirstOrDefault()
            ?? Directory.GetFiles(DataDir, "gpu-auto.*").FirstOrDefault();
    }

    /// <summary>Расмни ўчиради (кейин яна интернетдан қидирилади).</summary>
    public static void ClearImages()
    {
        foreach (var f in Directory.GetFiles(DataDir, "gpu-*.*")) File.Delete(f);
    }

    /// <summary>Фойдаланувчи танлаган расмни нусхалайди.</summary>
    public static void SetCustomImage(string sourcePath)
    {
        foreach (var f in Directory.GetFiles(DataDir, "gpu-custom.*")) File.Delete(f);
        File.Copy(sourcePath, Path.Combine(DataDir, "gpu-custom" + Path.GetExtension(sourcePath).ToLowerInvariant()));
    }

    /// <summary>
    /// Wikimedia Commons'дан АЙНАН шу бренд ва модел расмини қидиради (эркин лицензияли расмлар).
    /// Бошқа модел расми "сизники" бўлиб кўринмаслиги учун номида бренд ҳам, модел рақами ҳам бўлиши шарт.
    /// </summary>
    public async Task<bool> TryDownloadImageAsync()
    {
        if (ImageFile() != null || string.IsNullOrEmpty(Brand)) return ImageFile() != null;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("GameMOD/1.0 (fan control app)");

            string number = Regex.Match(ShortModel, @"\d{3,4}").Value;   // "3080"
            string q = Uri.EscapeDataString($"{Brand} {ShortModel}");
            string url = "https://commons.wikimedia.org/w/api.php?action=query&format=json&generator=search" +
                         "&gsrnamespace=6&gsrlimit=20&prop=imageinfo&iiprop=url|mime&iiurlwidth=900&gsrsearch=" + q;

            using var doc = JsonDocument.Parse(await http.GetStringAsync(url));
            if (!doc.RootElement.TryGetProperty("query", out var query)) return false;

            foreach (var page in query.GetProperty("pages").EnumerateObject().Select(p => p.Value))
            {
                string title = page.GetProperty("title").GetString() ?? "";
                if (!title.Contains(Brand, StringComparison.OrdinalIgnoreCase)) continue;
                if (!Regex.IsMatch(title, $@"(?<!\d){number}(?!\d)")) continue;          // 3080, лекин 30800 эмас
                if (Regex.IsMatch(title, $@"{number}\s*(Ti|Super)", RegexOptions.IgnoreCase)
                    != Regex.IsMatch(ShortModel, @"(Ti|Super)", RegexOptions.IgnoreCase)) continue;

                var info = page.GetProperty("imageinfo")[0];
                string mime = info.GetProperty("mime").GetString() ?? "";
                if (mime is not ("image/jpeg" or "image/png")) continue;
                string thumb = info.GetProperty("thumburl").GetString()!;

                byte[] bytes = await http.GetByteArrayAsync(thumb);
                string ext = mime == "image/png" ? ".png" : ".jpg";
                await File.WriteAllBytesAsync(Path.Combine(DataDir, "gpu-auto" + ext), bytes);
                return true;
            }
        }
        catch { }
        return false;
    }

    /// <summary>Чизма тасвирдаги кулерлар сони: Founders Edition — 2, бошқа брендларнинг 3080+ — 3.</summary>
    public int DefaultFanCount()
    {
        if (Brand == "NVIDIA") return 2;
        var m = Regex.Match(ShortModel, @"(\d)0(\d)0");
        if (m.Success && int.Parse(m.Groups[2].Value) >= 7) return 3;   // xx70 ва юқориси
        return 2;
    }
}
