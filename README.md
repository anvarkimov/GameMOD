<p align="center"><img src="gamemod-preview.png" width="96" alt="GameMOD"></p>

# GameMOD

**Ўзбекча** · [Русский](#русский) · [English](#english)

Windows учун кулерлар ва видеокарта андервольти бошқаруви.

- **Game Mode**: битта тугма билан видеокарта ва корпусдаги ҳамма кулерлар 100% да айланади.
- Видеокарта ва корпус кулерлари учун алоҳида тезлик: Авто, 30/50/70/100% ёки ползунок.
- **GPU андервольти** (NVIDIA): частота силжиши ва максимал частота. MSI Afterburner'даги эгри чизиқ ўрнига ишлатилади. Рақамни ўзгартирсангиз, ўзи қўлланади. Бошида ўчиқ бўлади ва ҳар бир видеокарта учун алоҳида сақланади: карта алмашса, эски созлама янги картага қўлланмайди.
- Трей, Windows билан бирга ишга тушиш, 5 та ранг темаси, учта тил: ўзбек, рус ва инглиз.
- Дастурнинг ўзидан GitHub Releases орқали янгиланади.

**Талаблар:** Windows 10/11 x64, [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0), WebView2 Runtime (Windows 11 да бор), она плата кулерлари учун [PawnIO](https://pawnio.eu) драйвери. Дастур администратор ҳуқуқида ишлайди.

**Ўрнатиш:** [Releases](../../releases/latest) саҳифасидан `GameMOD-x.y.z-win-x64.zip` ни юклаб, бирор папкага очинг ва `GameMOD.exe` ни ишга туширинг.

> ⚠️ Андервольт ва кулер тезлигини ўзгартиришни ўз масъулиятингиз билан қилинг. Ёпилганда кулерлар автоматик режимга қайтади.

## Русский

Управление вентиляторами и андервольтом видеокарты для Windows.

- **Game Mode**: одной кнопкой все вентиляторы видеокарты и корпуса крутятся на 100%.
- Отдельная скорость для вентиляторов видеокарты и корпуса.
- **Андервольт GPU** (NVIDIA): сдвиг частоты и максимальная частота применяются сами, без кнопки.
- Трей, автозапуск с Windows, 5 тем, языки: узбекский, русский, английский.
- Обновляется прямо из программы через GitHub Releases.

**Требования:** Windows 10/11 x64, .NET 10 Desktop Runtime, WebView2 Runtime, драйвер PawnIO для вентиляторов материнской платы. Нужны права администратора.

## English

Fan and GPU undervolt control for Windows.

- **Game Mode**: one button runs every GPU and case fan at 100%.
- Separate speed for GPU fans and case fans.
- **GPU undervolt** (NVIDIA): clock offset and max clock, applied automatically. Off by default and saved per graphics card, so a new card never gets the old card's values.
- Tray, start with Windows, 5 colour themes, Uzbek / Russian / English.
- Updates itself from GitHub Releases.

**Requirements:** Windows 10/11 x64, .NET 10 Desktop Runtime, WebView2 Runtime, PawnIO driver for motherboard fans. Runs as administrator.

## Build / release

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o publish
```

A new release is built by GitHub Actions when a version tag is pushed:

```powershell
git tag v1.2.0
git push origin v1.2.0
```

Uses [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0) and NVIDIA NVAPI/NVML.
