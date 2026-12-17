namespace GameMOD;

internal static class Program
{
    private const string MutexName = @"Global\GameMOD_SingleInstance";
    private const string ShowEventName = @"Global\GameMOD_Show";

    [STAThread]
    private static void Main(string[] args)
    {
        // Битта нусха: иккинчи марта очилса, ишлаётган GameMOD ойнасини кўрсатади.
        using var mutex = new Mutex(true, MutexName, out bool first);
        if (!first)
        {
            if (EventWaitHandle.TryOpenExisting(ShowEventName, out var ev))
                ev.Set();
            return;
        }

        ApplicationConfiguration.Initialize();
        bool startInTray = args.Contains("--tray", StringComparer.OrdinalIgnoreCase);

        var settings = Settings.Load();
        Lang.Current = Lang.Normalize(settings.Language);

        FanController fans;
        try
        {
            fans = new FanController();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                Lang.T("hwFail") + "\n\n" + ex.Message + "\n\n" + Lang.T("hwHint"),
                "GameMOD", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using var uv = new Undervolt();
        using (fans)
        {
            var form = new MainForm(fans, uv, settings, startInTray);

            using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
            var waiter = new Thread(() =>
            {
                try
                {
                    while (showEvent.WaitOne())
                    {
                        if (form.IsDisposed) return;
                        form.BeginInvoke(form.ShowFromTray);
                    }
                }
                catch { /* дастур ёпиляпти */ }
            }) { IsBackground = true };
            waiter.Start();

            Application.Run(form);
        }
        // Андервольт дастур ёпилгандан кейин ҳам қолади (Afterburner каби) — компьютер қайта ёқилгунча.
    }
}
