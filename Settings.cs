using System.Text.Json;

namespace GameMOD;

/// <summary>Созламалар — exe ёнидаги gamemod.json файлида сақланади.</summary>
public sealed class Settings
{
    public bool UndervoltEnabled { get; set; } = true;
    public int CoreOffsetMHz { get; set; } = 90;     // Afterburner'даги +90
    public int MaxClockMHz { get; set; } = 1875;     // 1875 MHz @ 925 mV

    /// <summary>null — автоматик, акс ҳолда фоиз.</summary>
    public int? GpuFanPercent { get; set; }
    public int? CaseFanPercent { get; set; }

    /// <summary>Ранг темаси: red, cyan, green, purple, orange.</summary>
    public string Theme { get; set; } = "red";

    /// <summary>Тил: uz, ru, en.</summary>
    public string Language { get; set; } = "uz";

    /// <summary>Ишга тушганда ва ҳар 6 соатда GitHub'дан янги версияни текширсин.</summary>
    public bool AutoCheckUpdates { get; set; } = true;

    /// <summary>Видеокарта чизмасидаги кулерлар сони (null — моделдан аниқланади).</summary>
    public int? GpuFanCount { get; set; }

    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "gamemod.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch { }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
