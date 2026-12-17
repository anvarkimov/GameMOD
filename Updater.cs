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
    private string? _assetDigest;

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

    /// <summary>Охирги релизни текширади. true — янги версия бор.</summary>
    public async Task<bool> CheckAsync()
    {
        if (State is Phase.Checking or Phase.Downloading) return false;
        Set(Phase.Checking);
        try
        {
            using var resp = await Http.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                LastCheck = DateTime.Now;
                Set(Phase.UpToDate); // ҳали релиз йўқ
                return false;
            }
            resp.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var root = doc.RootElement;

            string tag = root.GetProperty("tag_name").GetString() ?? "";
            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest))
                throw new InvalidOperationException("tag: " + tag);

            _assetUrl = null;
            _assetDigest = null;
            foreach (var a in root.GetProperty("assets").EnumerateArray())
            {
                string name = a.GetProperty("name").GetString() ?? "";
                if (!name.EndsWith("-win-x64.zip", StringComparison.OrdinalIgnoreCase)) continue;
                _assetUrl = a.GetProperty("browser_download_url").GetString();
                if (a.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String)
                    _assetDigest = d.GetString();
                break;
            }

            LatestVersion = latest.ToString(3);
            Notes = root.TryGetProperty("body", out var b) ? b.GetString() : null;
            LastCheck = DateTime.Now;

            bool newer = Normalize(latest) > Normalize(Current) && _assetUrl != null;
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

            // GitHub ҳар бир файл учун SHA-256 беради — юклангани бузилмаганини текширамиз.
            if (_assetDigest?.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) == true)
            {
                await using var fs = File.OpenRead(zip);
                string hash = Convert.ToHexString(await SHA256.HashDataAsync(fs));
                if (!hash.Equals(_assetDigest[7..], StringComparison.OrdinalIgnoreCase))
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
