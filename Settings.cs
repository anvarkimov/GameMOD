using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameMOD;

/// <summary>Созламалар — exe ёнидаги gamemod.json файлида сақланади.</summary>
public sealed class UndervoltProfile
{
    /// <summary>Фақат кўриш учун: қайси карта эканини json'да билиш осон бўлсин.</summary>
    public string Name { get; set; } = "";
    public bool Enabled { get; set; }
    public int OffsetMHz { get; set; }
    /// <summary>null — картанинг ўз максимуми.</summary>
    public int? MaxClockMHz { get; set; }
}

public sealed class Settings
{
    /// <summary>
    /// Андервольт ҳар бир видеокарта учун алоҳида (калит — NVML GPU UUID).
    /// Карта алмашса, эски созлама янги картага қўлланмайди.
    /// </summary>
    public Dictionary<string, UndervoltProfile> Undervolt { get; set; } = new();

    // 1.1.2 гача битта умумий андервольт сақланарди. Улар фақат ўқилади ва
    // ҳозирги видеокартага кўчирилади (MigrateUndervolt), кейин файлдан ўчади.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? UndervoltEnabled { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? CoreOffsetMHz { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? MaxClockMHz { get; set; }

    /// <summary>Эски умумий андервольтни шу картага боғлайди. true — нимадир кўчирилди.</summary>
    public bool MigrateUndervolt(string gpuId, string gpuName)
    {
        if (UndervoltEnabled == null && CoreOffsetMHz == null && MaxClockMHz == null) return false;
        if (!Undervolt.ContainsKey(gpuId))
            Undervolt[gpuId] = new UndervoltProfile
            {
                Name = gpuName,
                Enabled = UndervoltEnabled ?? false,
                OffsetMHz = CoreOffsetMHz ?? 0,
                MaxClockMHz = MaxClockMHz,
            };
        UndervoltEnabled = null;
        CoreOffsetMHz = null;
        MaxClockMHz = null;
        return true;
    }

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
