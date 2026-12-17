using LibreHardwareMonitor.Hardware;

namespace GameMOD;

public enum FanGroup { Gpu, Case }

/// <summary>Видеокарта ва она платадаги барча бошқариладиган кулерларни топади ва бошқаради.</summary>
public sealed class FanController : IDisposable
{
    private readonly Computer _computer;
    private readonly UpdateVisitor _visitor = new();

    public FanController()
    {
        _computer = new Computer
        {
            IsGpuEnabled = true,         // видеокарта кулерлари
            IsMotherboardEnabled = true, // она плата (SuperIO) — CPU ва корпус кулерлари
            IsControllerEnabled = true,  // AIO / фан контроллерлар (агар бўлса)
        };
        _computer.Open();
        Refresh();
    }

    public void Refresh() => _computer.Accept(_visitor);

    /// <summary>Фоизда бошқариладиган барча каналлар.</summary>
    public IEnumerable<ISensor> ControlSensors() =>
        AllSensors().Where(s => s.SensorType == SensorType.Control && s.Control != null);

    /// <summary>Айланиш тезлиги (RPM) сенсорлари.</summary>
    public IEnumerable<ISensor> FanSensors() =>
        AllSensors().Where(s => s.SensorType == SensorType.Fan);

    public IEnumerable<ISensor> TempSensors() =>
        AllSensors().Where(s => s.SensorType == SensorType.Temperature);

    public IEnumerable<ISensor> GpuClockSensors() =>
        AllSensors().Where(s => s.SensorType == SensorType.Clock && s.Name == "GPU Core"
                                && s.Hardware.HardwareType == HardwareType.GpuNvidia);

    public IEnumerable<IHardware> AllHardware()
    {
        foreach (var hw in _computer.Hardware)
        {
            yield return hw;
            foreach (var sub in hw.SubHardware)
                yield return sub;
        }
    }

    public IEnumerable<ISensor> Sensors() => AllSensors();

    public IHardware? Gpu() => _computer.Hardware.FirstOrDefault(h =>
        h.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel);

    private IEnumerable<ISensor> AllSensors() => AllHardware().SelectMany(h => h.Sensors);

    /// <summary>Барча кулерларни берилган фоизга қўяди. Нечта каналга қўйилганини қайтаради.</summary>
    public int SetAll(float percent)
    {
        int count = 0;
        foreach (var s in ControlSensors())
        {
            var c = s.Control;
            float value = Math.Clamp(percent, c.MinSoftwareValue, c.MaxSoftwareValue);
            try
            {
                c.SetSoftware(value);
                count++;
            }
            catch
            {
                // баъзи каналлар бошқарувни қабул қилмайди — ўтказиб юборамиз
            }
        }
        return count;
    }

    public static bool IsGpu(ISensor s) =>
        s.Hardware.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel;

    /// <summary>
    /// Бир гуруҳ кулерларини қўяди: percent = null — автоматик режим (BIOS/драйвер),
    /// акс ҳолда берилган фоиз. Нечта каналга қўйилганини қайтаради.
    /// </summary>
    public int SetGroup(FanGroup group, float? percent)
    {
        int count = 0;
        foreach (var s in ControlSensors().Where(s => IsGpu(s) == (group == FanGroup.Gpu)))
        {
            var c = s.Control;
            try
            {
                if (percent is float p)
                    c.SetSoftware(Math.Clamp(p, c.MinSoftwareValue, c.MaxSoftwareValue));
                else if (c.ControlMode != ControlMode.Default)
                    c.SetDefault();
                count++;
            }
            catch { }
        }
        return count;
    }

    /// <summary>Кулерларни яна BIOS/драйвер автоматик режимига қайтаради.</summary>
    public void RestoreDefaults()
    {
        foreach (var s in ControlSensors())
        {
            try { s.Control.SetDefault(); } catch { }
        }
    }

    public void Dispose()
    {
        RestoreDefaults();
        _computer.Close();
    }

    private sealed class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer) => computer.Traverse(this);

        public void VisitHardware(IHardware hardware)
        {
            hardware.Update();
            foreach (var sub in hardware.SubHardware)
                sub.Accept(this);
        }

        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }
}
