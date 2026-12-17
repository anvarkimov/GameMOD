using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GameMOD;

/// <summary>
/// GitHub Releases орқали янгиланиш: охирги релизни текширади, zip'ни юклаб олади,
/// дастур ёпилгандан кейин файлларни алмаштириб, уни қайта ишга туширади.
/// </summary>
public sealed class Updater
{
    /// <summary>GitHub омбори: "эгаси/номи".</summary>
    public const string Repo = "anvarkimov/GameMOD";

    public static string RepoUrl => $"https://github.com/{Repo}";

    public static Version Current { get; } = ReadCurrentVersion();

    public enum Phase { Idle, Checking, UpToDate, Available, Downloading, Ready, Error }

    public Phase State { get; private set; } = Phase.Idle;
    public string? LatestVersion { get; private set; }
    public string? Notes { get; private set; }
    public string? Error { get; private set; }
    public int Progress { get; private set; }
    public DateTime? LastCheck { get; private set; }

    private string? _assetUrl;

    public event Action? Changed;

    private static readonly HttpClient Http = CreateHttp();

    private static HttpClient CreateHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"GameMOD-updater/{ReadCurrentVersion()}");
        h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return h;
    }

    private static Version ReadCurrentVersion()
    {
        string? v = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        v = v?.Split('+')[0];
        return Version.TryParse(v, out var parsed) ? parsed : new Version(0, 0, 0);
    }

    private void Set(Phase p, string? error = null)
    {
        State = p;
        Error = error;
        Changed?.Invoke();
    }

    // Редиректга эргашмайдиган клиент: github.com/.../releases/latest → .../releases/tag/vX.Y.Z
    private static readonly HttpClient NoRedirect = CreateNoRedirect();

    private static HttpClient CreateNoRedirect()
    {
        var h = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(30) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"GameMOD-updater/{ReadCurrentVersion()}");
        return h;
    }

    /// <summary>
    /// Охирги релизни текширади. true — янги версия бор.
    /// GitHub API битта IP учун соатига 60 сўров беради (умумий IP'да тез тугайди),
    /// шунинг учун версияни лимитсиз releases/latest редиректидан оламиз.
    /// </summary>
    public async Task<bool> CheckAsync()
    {
        if (State is Phase.Checking or Phase.Downloading) return false;
        Set(Phase.Checking);
        try
        {
            using var resp = await NoRedirect.GetAsync($"https://github.com/{Repo}/releases/latest");
            string? location = resp.Headers.Location?.ToString();
            if ((int)resp.StatusCode is < 300 or >= 400 || location == null || !location.Contains("/releases/tag/"))
            {
                LastCheck = DateTime.Now;
                Set(Phase.UpToDate); // ҳали релиз йўқ
                return false;
            }

            string tag = Uri.UnescapeDataString(location[(location.LastIndexOf('/') + 1)..]);
            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest))
                throw new InvalidOperationException("tag: " + tag);

            string ver = latest.ToString(3);
            string asset = $"GameMOD-{ver}-win-x64.zip";
            _assetUrl = $"https://github.com/{Repo}/releases/download/{tag}/{asset}";
            LatestVersion = ver;
            Notes = null;
            LastCheck = DateTime.Now;

            bool newer = Normalize(latest) > Normalize(Current);
            if (newer) await TryLoadNotesAsync(tag);
            Set(newer ? Phase.Available : Phase.UpToDate);
            return newer;
        }
        catch (Exception ex)
        {
            LastCheck = DateTime.Now;
            Set(Phase.Error, ex.Message);
            return false;
        }
    }

    /// <summary>Релиз ёзуви — API орқали, лимит тугаган бўлса шунчаки кўрсатилмайди.</summary>
    private async Task TryLoadNotesAsync(string tag)
    {
        try
        {
            using var doc = JsonDocument.Parse(
                await Http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/tags/{tag}"));
            Notes = doc.RootElement.TryGetProperty("body", out var b) ? b.GetString() : null;
        }
        catch { }
    }

    /// <summary>Релиздаги .sha256 файлидан кутилаётган хешни олади.</summary>
    private async Task<string> ExpectedHashAsync()
    {
        string text = await Http.GetStringAsync(_assetUrl + ".sha256");
        string hash = text.Trim().Split(' ', '\t', '\r', '\n')[0];
        if (hash.Length != 64) throw new InvalidDataException("bad .sha256 file");
        return hash;
    }

    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    private static string WorkDir => Path.Combine(GpuInfo.DataDir, "update");

    /// <summary>Янги версияни юклаб олади ва текширади. Кейин <see cref="LaunchInstaller"/> чақирилади.</summary>
    public async Task<bool> DownloadAsync()
    {
        if (State != Phase.Available || _assetUrl == null) return false;
        Progress = 0;
        Set(Phase.Downloading);
        try
        {
            if (Directory.Exists(WorkDir)) Directory.Delete(WorkDir, true);
            Directory.CreateDirectory(WorkDir);
            string zip = Path.Combine(WorkDir, "package.zip");

            using (var resp = await Http.GetAsync(_assetUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? 0;
                await using var src = await resp.Content.ReadAsStreamAsync();
                await using var dst = File.Create(zip);
                var buf = new byte[81920];
                long done = 0;
                int n;
                while ((n = await src.ReadAsync(buf)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n));
                    done += n;
                    int p = total > 0 ? (int)(done * 100 / total) : 0;
                    if (p != Progress) { Progress = p; Changed?.Invoke(); }
                }
            }

            // Юклангани бузилмаганини (ва релиздаги файлнинг ўзи эканини) SHA-256 билан текширамиз.
            string expected = await ExpectedHashAsync();
            await using (var fs = File.OpenRead(zip))
            {
                string hash = Convert.ToHexString(await SHA256.HashDataAsync(fs));
                if (!hash.Equals(expected, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SHA-256 mismatch");
            }

            string newDir = Path.Combine(WorkDir, "new");
            ZipFile.ExtractToDirectory(zip, newDir);
            if (!File.Exists(Path.Combine(newDir, "GameMOD.exe")))
                throw new InvalidDataException("GameMOD.exe not found in package");

            Progress = 100;
            Set(Phase.Ready);
            return true;
        }
        catch (Exception ex)
        {
            Set(Phase.Error, ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Ёрдамчи скриптни ишга туширади: у шу жараён ёпилишини кутади, файлларни алмаштиради
    /// (gamemod.json созламаларига тегмайди) ва GameMOD'ни қайта очади. Кейин дастур ўзи ёпилиши керак.
    /// </summary>
    public void LaunchInstaller(bool restartInTray)
    {
        string installDir = AppContext.BaseDirectory.TrimEnd('\\');
        string newDir = Path.Combine(WorkDir, "new");
        int pid = Environment.ProcessId;
        string args = restartInTray ? "--tray" : "";
        string log = Path.Combine(WorkDir, "install.log");

        string script = $"""
            @echo off
            chcp 65001 >nul
            :wait
            tasklist /fi "PID eq {pid}" 2>nul | find "{pid}" >nul && (timeout /t 1 /nobreak >nul & goto wait)
            robocopy "{newDir}" "{installDir}" /e /xf gamemod.json /r:10 /w:1 /np /njh /njs > "{log}"
            if errorlevel 8 (echo FAILED >> "{log}")
            start "" "{installDir}\GameMOD.exe" {args}
            """;
        string cmd = Path.Combine(WorkDir, "install.cmd");
        File.WriteAllText(cmd, script, new UTF8Encoding(false));

        Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"{cmd}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = WorkDir,
        });
    }
}
