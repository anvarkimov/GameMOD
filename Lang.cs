namespace GameMOD;

/// <summary>C# томонидаги матнлар (трей, ойнача хабарлар). Интерфейс матнлари ui\app.js да.</summary>
public static class Lang
{
    public static readonly string[] Supported = { "uz", "ru", "en" };

    public static string Current { get; set; } = "uz";

    private static readonly Dictionary<string, (string Uz, string Ru, string En)> Texts = new()
    {
        ["open"] = ("Очиш", "Открыть", "Open"),
        ["exit"] = ("Чиқиш", "Выход", "Exit"),
        ["trayOn"] = ("GameMOD — Game Mode ёқиқ", "GameMOD — Game Mode включён", "GameMOD — Game Mode on"),
        ["trayOff"] = ("GameMOD — Game Mode ўчиқ", "GameMOD — Game Mode выключен", "GameMOD — Game Mode off"),
        ["toTrayTitle"] = ("GameMOD трейда ишлаяпти", "GameMOD работает в трее", "GameMOD is still running in the tray"),
        ["toTrayText"] = ("Тўлиқ ёпиш учун трей иконкасига ўнг тугма → «Чиқиш».",
                          "Чтобы закрыть полностью: правый клик по значку в трее → «Выход».",
                          "To quit completely, right-click the tray icon → Exit."),
        ["autostartFail"] = ("Автозапускни ўзгартириб бўлмади.", "Не удалось изменить автозапуск.", "Could not change autostart."),
        ["pickTitle"] = ("Видеокартангиз расмини танланг", "Выберите фото вашей видеокарты", "Choose a photo of your graphics card"),
        ["pickFilter"] = ("Расмлар", "Изображения", "Images"),
        ["webFail"] = ("Интерфейсни очиб бўлмади (WebView2):", "Не удалось открыть интерфейс (WebView2):", "Could not open the interface (WebView2):"),
        ["updateTitle"] = ("GameMOD янгиланиши", "Обновление GameMOD", "GameMOD update"),
        ["updateBalloon"] = ("Янги версия {0} мавжуд. Ўрнатиш учун созламаларни очинг.",
                             "Доступна новая версия {0}. Откройте настройки, чтобы установить.",
                             "Version {0} is available. Open settings to install it."),
        ["hwFail"] = ("Қурилмаларни очиб бўлмади:", "Не удалось открыть устройства:", "Could not open the hardware:"),
        ["hwHint"] = (
            "Дастурни администратор сифатида ишга туширинг ва PawnIO драйвери ўрнатилганини текширинг.",
            "Запустите программу от имени администратора и проверьте, что установлен драйвер PawnIO.",
            "Run the app as administrator and make sure the PawnIO driver is installed."),
    };

    public static string T(string key)
    {
        if (!Texts.TryGetValue(key, out var t)) return key;
        return Current switch { "ru" => t.Ru, "en" => t.En, _ => t.Uz };
    }

    public static string Normalize(string? code) =>
        Supported.Contains(code ?? "") ? code! : "uz";
}
