using System.Diagnostics;

namespace GameMOD;

/// <summary>
/// Windows билан бирга ишга тушиш. Дастур админ ҳуқуқида ишлагани учун оддий "Run" реестр калити
/// ишламайди (Windows уни ўтказиб юборади) — шунинг учун Task Scheduler'да "энг юқори ҳуқуқ" билан
/// тизимга киришда (logon) ишга тушадиган вазифа яратилади. UAC ойнаси чиқмайди.
/// </summary>
public static class Autostart
{
    private const string TaskName = "GameMOD";

    public static bool IsEnabled() => Run("/query", "/tn", TaskName) == 0;

    public static bool Enable()
    {
        string exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "GameMOD.exe");
        return Run("/create", "/f", "/tn", TaskName,
                   "/tr", $"\"{exe}\" --tray",
                   "/sc", "onlogon", "/rl", "highest", "/delay", "0000:15") == 0;
    }

    public static bool Disable() => Run("/delete", "/f", "/tn", TaskName) == 0;

    private static int Run(params string[] args)
    {
        var psi = new ProcessStartInfo("schtasks.exe")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        p.WaitForExit(10000);
        return p.ExitCode;
    }
}
