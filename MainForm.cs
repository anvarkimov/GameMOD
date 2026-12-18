using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using LibreHardwareMonitor.Hardware;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace GameMOD;

/// <summary>
/// Асосий ойна: интерфейс HTML/CSS'да (ui\ папка, WebView2), бошқарув C#'да.
/// C# ҳар сонияда ҳолатни JSON қилиб юборади, интерфейс буйруқларни JSON қилиб қайтаради.
/// </summary>
public sealed class MainForm : Form
{
    private const int MinPercent = 30; // хавфсизлик: кулерлар бундан секин айланмасин

    private readonly FanController _fans;
    private readonly Undervolt _uv;
    private readonly Settings _settings;
    private readonly GpuInfo _gpu;
    private readonly WebView2 _web;
    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _trayGameMode;
    private readonly ToolStripMenuItem _trayOpen;
    private readonly ToolStripMenuItem _trayExit;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly System.Windows.Forms.Timer _updateTimer;
    private readonly Updater _updater = new();
    private string? _notifiedVersion;

    private bool _gameMode;
    private bool _allowShow;
    private bool _webReady;
    private bool _webInitStarted;
    private string _uvStatus = "";   // off | applied | error | nodriver
    private string _uvError = "";
    private int? _uvReadOffset;
    private bool _exiting;        // true — трейдаги «Чиқиш» ёки янгиланиш: ростдан ёпилади
    private bool _toTrayHintShown; // «трейда ишлаяпти» хабари бир марта кўрсатилади
    private bool _uvNewGpu; // бошқа картага созланган андервольт бор, бу карта учун эса йўқ

    /// <summary>Шу видеокартанинг андервольт созламаси (йўқ бўлса null).</summary>
    private UndervoltProfile? UvProfile =>
        _uv.GpuId != null && _settings.Undervolt.TryGetValue(_uv.GpuId, out var p) ? p : null;
    private string? _imageVersion;
    private bool _autostart = Autostart.IsEnabled(); // schtasks'ни ҳар сонияда чақирмаслик учун

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public MainForm(FanController fans, Undervolt uv, Settings settings, bool startInTray)
    {
        _fans = fans;
        _uv = uv;
        _settings = settings;
        _allowShow = !startInTray;
        _gpu = new GpuInfo(_fans.Gpu()?.Name ?? "GPU");

        Text = "GameMOD";
        Icon = AppIcon;
        BackColor = Color.FromArgb(12, 12, 18);
        ClientSize = new Size(1040, 780);
        MinimumSize = new Size(900, 660);
        StartPosition = FormStartPosition.CenterScreen;

        _web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(12, 12, 18) };
        Controls.Add(_web);

        // --- Трей ---
        _trayGameMode = new ToolStripMenuItem("Game Mode", null, (_, _) => SetGameMode(!_gameMode));
        var menu = new ContextMenuStrip();
        menu.Items.Add(_trayGameMode);
        _trayOpen = new ToolStripMenuItem("", null, (_, _) => ShowFromTray());
        _trayExit = new ToolStripMenuItem("", null, (_, _) => ExitApp());
        menu.Items.Add(_trayOpen);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_trayExit);
        _tray = new NotifyIcon
        {
            Icon = new Icon(AppIcon, System.Windows.Forms.SystemInformation.SmallIconSize),
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowFromTray();
        UpdateTrayTexts();

        _timer = new System.Windows.Forms.Timer { Interval = 1000 };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();

        if (_uv.Available && _uv.GpuId != null)
        {
            if (_settings.MigrateUndervolt(_uv.GpuId, _uv.GpuName)) _settings.Save();
            _uvNewGpu = UvProfile == null && _settings.Undervolt.Count > 0;
        }
        ApplyUndervolt(userAction: false);
        Tick();

        // --- Янгиланишлар: 20 сониядан кейин, кейин ҳар 6 соатда ---
        _updater.Changed += () => { if (IsHandleCreated) BeginInvoke(PushState); };
        _updateTimer = new System.Windows.Forms.Timer { Interval = 20_000 };
        _updateTimer.Tick += async (_, _) =>
        {
            _updateTimer.Interval = 6 * 60 * 60 * 1000;
            if (_settings.AutoCheckUpdates) await CheckForUpdates(notify: true);
        };
        _updateTimer.Start();

        // Расм бўлмаса — интернетдан айнан шу моделни қидиради (фонда).
        _ = Task.Run(async () =>
        {
            if (await _gpu.TryDownloadImageAsync() && IsHandleCreated)
                BeginInvoke(PushState);
        });
    }

    private static readonly Icon AppIcon =
        Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application;

    // ---------------- WebView2 ----------------

    private async void InitWeb()
    {
        if (_webInitStarted) return;
        _webInitStarted = true;
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(GpuInfo.DataDir, "WebView2"));
            await _web.EnsureCoreWebView2Async(env);
            var core = _web.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.SetVirtualHostNameToFolderMapping("app.gamemod", Path.Combine(AppContext.BaseDirectory, "ui"),
                CoreWebView2HostResourceAccessKind.Deny);
            // DenyCors: app.gamemod саҳифаси <img> орқали кўрсата олади (Deny буни ҳам блоклайди),
            // лекин fetch/XHR билан ўқий олмайди.
            core.SetVirtualHostNameToFolderMapping("data.gamemod", GpuInfo.DataDir,
                CoreWebView2HostResourceAccessKind.DenyCors);
            core.WebMessageReceived += OnWebMessage;
            core.NavigationCompleted += (_, _) => { _webReady = true; PushState(); };
            core.Navigate("https://app.gamemod/index.html");
        }
        catch (Exception ex)
        {
            MessageBox.Show(Lang.T("webFail") + "\n\n" + ex.Message, "GameMOD",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        JsonNode? msg;
        try { msg = JsonNode.Parse(e.WebMessageAsJson); } catch { return; }
        if (msg is null) return;

        switch ((string?)msg["cmd"])
        {
            case "gameMode":
                SetGameMode((bool?)msg["on"] ?? false);
                break;

            case "fanGroup":
                int? p = (int?)msg["percent"];
                if (p is int v) p = Math.Clamp(v, MinPercent, 100);
                if ((string?)msg["group"] == "gpu") _settings.GpuFanPercent = p;
                else _settings.CaseFanPercent = p;
                _settings.Save();
                ApplyFans();
                break;

            case "undervolt":
                if (!_uv.Available || _uv.GpuId == null) break;
                var prof = UvProfile ?? new UndervoltProfile { Name = _uv.GpuName };
                prof.Enabled = (bool?)msg["enabled"] ?? prof.Enabled;
                prof.OffsetMHz = Math.Clamp((int?)msg["offset"] ?? prof.OffsetMHz, -300, 300);
                prof.MaxClockMHz = Math.Clamp((int?)msg["max"] ?? prof.MaxClockMHz ?? _uv.MaxSupportedMHz,
                    600, Math.Max(2200, _uv.MaxSupportedMHz));
                _settings.Undervolt[_uv.GpuId] = prof;
                _uvNewGpu = false;
                _settings.Save();
                ApplyUndervolt(userAction: true);
                break;

            case "autostart":
                bool on = (bool?)msg["on"] ?? false;
                if (on ? Autostart.Enable() : Autostart.Disable()) _autostart = on;
                else
                    MessageBox.Show(Lang.T("autostartFail"), "GameMOD", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                break;

            case "theme":
                _settings.Theme = (string?)msg["name"] ?? "red";
                _settings.Save();
                break;

            case "language":
                Lang.Current = Lang.Normalize((string?)msg["name"]);
                _settings.Language = Lang.Current;
                _settings.Save();
                UpdateTrayTexts();
                break;

            case "autoUpdate":
                _settings.AutoCheckUpdates = (bool?)msg["on"] ?? true;
                _settings.Save();
                break;

            case "checkUpdate":
                _ = CheckForUpdates(notify: false);
                break;

            case "installUpdate":
                _ = InstallUpdate();
                break;

            case "openRepo":
                try { Process.Start(new ProcessStartInfo("explorer.exe", Updater.RepoUrl)); } catch { }
                break;

            case "fanCount":
                int? fc = (int?)msg["count"];
                _settings.GpuFanCount = fc is 1 or 2 or 3 ? fc : null;
                _settings.Save();
                break;

            case "clearImage":
                try { GpuInfo.ClearImages(); _imageVersion = null; } catch { }
                break;

            case "pickImage":
                using (var dlg = new OpenFileDialog
                {
                    Title = Lang.T("pickTitle"),
                    Filter = Lang.T("pickFilter") + "|*.jpg;*.jpeg;*.png;*.webp",
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        try { GpuInfo.SetCustomImage(dlg.FileName); _imageVersion = null; }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "GameMOD"); }
                    }
                }
                break;
        }
        PushState();
    }

    // ---------------- Янгиланиш ----------------

    private async Task CheckForUpdates(bool notify)
    {
        bool newer = await _updater.CheckAsync();
        if (newer && notify && _notifiedVersion != _updater.LatestVersion)
        {
            _notifiedVersion = _updater.LatestVersion;
            _tray.ShowBalloonTip(8000, Lang.T("updateTitle"),
                string.Format(Lang.T("updateBalloon"), _updater.LatestVersion), ToolTipIcon.Info);
        }
    }

    private async Task InstallUpdate()
    {
        if (!await _updater.DownloadAsync()) return;
        _updater.LaunchInstaller(restartInTray: !Visible);
        ExitApp(); // скрипт шу жараён ёпилишини кутиб, файлларни алмаштиради ва қайта очади
    }

    // ---------------- Бошқарув ----------------

    private void SetGameMode(bool on)
    {
        _gameMode = on;
        if (!on)
        {
            _fans.SetGroup(FanGroup.Gpu, null);
            _fans.SetGroup(FanGroup.Case, null);
        }
        ApplyFans();
        UpdateTrayTexts();
        PushState();
    }

    private void UpdateTrayTexts()
    {
        _trayGameMode.Checked = _gameMode;
        _trayOpen.Text = Lang.T("open");
        _trayExit.Text = Lang.T("exit");
        _tray.Text = Lang.T(_gameMode ? "trayOn" : "trayOff");
    }

    private void ApplyFans()
    {
        if (_gameMode)
        {
            _fans.SetAll(100f);
            return;
        }
        _fans.SetGroup(FanGroup.Gpu, _settings.GpuFanPercent);
        _fans.SetGroup(FanGroup.Case, _settings.CaseFanPercent);
    }

    /// <param name="userAction">
    /// Фойдаланувчи ўчирганда картани стандартга қайтарамиз. Ишга тушганда эса созланмаган
    /// картага тегмаймиз — бошқа дастурда (масалан Afterburner) қилинган созламани бузмаслик учун.
    /// </param>
    private void ApplyUndervolt(bool userAction)
    {
        _uvError = "";
        _uvReadOffset = null;
        if (!_uv.Available)
        {
            _uvStatus = "nodriver";
            _uvError = _uv.Error ?? "";
            return;
        }
        var prof = UvProfile;
        if (prof is { Enabled: true })
        {
            if (_uv.Apply(prof.OffsetMHz, (uint)(prof.MaxClockMHz ?? _uv.MaxSupportedMHz)))
            {
                _uvStatus = "applied";
                _uvReadOffset = _uv.CurrentOffset();
            }
            else
            {
                _uvStatus = "error";
                _uvError = _uv.Error ?? "";
            }
        }
        else
        {
            if (userAction) _uv.Reset();
            _uvStatus = "off";
        }
    }

    private void Tick()
    {
        _fans.Refresh();
        ApplyFans(); // баъзи драйверлар бошқарувни қайтариб олади — танловни такрор қўямиз
        PushState();
    }

    // ---------------- Ҳолат → интерфейс ----------------

    private void PushState()
    {
        if (!_webReady || !Visible) return;
        try
        {
            _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(BuildState(), Json));
        }
        catch { }
    }

    private object BuildState()
    {
        var sensors = _fans.Sensors().ToList();
        float? Val(bool gpu, SensorType type, string name) =>
            sensors.FirstOrDefault(s => FanController.IsGpu(s) == gpu && s.SensorType == type && s.Name == name)?.Value;

        var gpuFans = sensors.Where(s => FanController.IsGpu(s) && s.SensorType == SensorType.Fan)
            .Select(s => new { name = s.Name, rpm = s.Value ?? 0, percent = Val(true, SensorType.Control, s.Name) })
            .ToList();

        var caseFans = sensors.Where(s => !FanController.IsGpu(s) && s.SensorType == SensorType.Fan)
            .Select(s => new
            {
                name = s.Name,
                rpm = s.Value ?? 0,
                percent = Val(false, SensorType.Control, s.Name),
            })
            .ToList();

        string? img = GpuInfo.ImageFile();
        if (img != null)
            _imageVersion ??= File.GetLastWriteTimeUtc(img).Ticks.ToString();

        return new
        {
            gameMode = _gameMode,
            theme = _settings.Theme,
            language = Lang.Current,
            autostart = _autostart,
            version = Updater.Current.ToString(3),
            gpuFanCountSetting = _settings.GpuFanCount,
            update = new
            {
                auto = _settings.AutoCheckUpdates,
                state = _updater.State.ToString().ToLowerInvariant(),
                latest = _updater.LatestVersion,
                notes = _updater.Notes,
                progress = _updater.Progress,
                error = _updater.Error,
                lastCheck = _updater.LastCheck?.ToString("HH:mm"),
            },
            minPercent = MinPercent,
            controlCount = _fans.ControlSensors().Count(),
            gpu = new
            {
                brand = _gpu.Brand,
                model = _gpu.Model,
                fanCount = _settings.GpuFanCount ?? _gpu.DefaultFanCount(),
                image = img == null ? null : $"https://data.gamemod/{Path.GetFileName(img)}?v={_imageVersion}",
                fans = gpuFans,
                clock = Val(true, SensorType.Clock, "GPU Core"),
                load = Val(true, SensorType.Load, "GPU Core"),
                power = Val(true, SensorType.Power, "GPU Package"),
                temp = Val(true, SensorType.Temperature, "GPU Core"),
                hotspot = Val(true, SensorType.Temperature, "GPU Hot Spot"),
                memTemp = Val(true, SensorType.Temperature, "GPU Memory Junction"),
            },
            caseFans,
            groups = new { gpu = _settings.GpuFanPercent, @case = _settings.CaseFanPercent },
            undervolt = new
            {
                enabled = UvProfile?.Enabled ?? false,
                offset = UvProfile?.OffsetMHz ?? 0,
                max = UvProfile?.MaxClockMHz ?? _uv.MaxSupportedMHz,
                newGpu = _uvNewGpu,
                status = _uvStatus,
                error = _uvError,
                readOffset = _uvReadOffset,
            },
        };
    }

    // ---------------- Трей ва ойна ----------------

    protected override void SetVisibleCore(bool value)
    {
        if (!_allowShow)
        {
            value = false;
            if (!IsHandleCreated) CreateHandle();
        }
        base.SetVisibleCore(value);
        if (value) InitWeb(); // интерфейс фақат ойна биринчи марта кўринганда юкланади
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
            ShowInTaskbar = false;
        }
    }

    public void ShowFromTray()
    {
        _allowShow = true;
        ShowInTaskbar = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        PushState();
    }

    /// <summary>Дастурни тўлиқ ёпади (фақат трей менюсидан ва янгиланишда).</summary>
    private void ExitApp()
    {
        _exiting = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // ✕ тугмаси (ва Alt+F4) ойнани трейга яширади. Windows ўчаётганда эса оддий ёпилади.
        if (!_exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            ShowInTaskbar = false;
            if (!_toTrayHintShown)
            {
                _toTrayHintShown = true;
                _tray.ShowBalloonTip(5000, Lang.T("toTrayTitle"), Lang.T("toTrayText"), ToolTipIcon.Info);
            }
            return;
        }

        _timer.Stop();
        _updateTimer.Stop();
        _tray.Visible = false;
        _tray.Dispose();
        _fans.RestoreDefaults(); // ёпилганда кулерлар автоматик режимга қайтади
        base.OnFormClosing(e);
    }
}
