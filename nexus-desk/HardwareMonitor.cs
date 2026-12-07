using LibreHardwareMonitor.Hardware;

namespace NexusDesk;

/// <summary>
/// Reads sensor values only. It does not change clocks, voltages, power limits or fan curves.
/// Sensor availability depends on the GPU, driver and Windows security configuration.
/// </summary>
public sealed class HardwareMonitor : IDisposable
{
    private readonly Computer computer = new()
    {
        IsCpuEnabled = true,
        IsGpuEnabled = true
    };

    private readonly object sync = new();
    private bool isOpen;
    private bool isDisposed;

    public HardwareSnapshot Read()
    {
        lock (sync)
        {
            if (isDisposed)
                throw new ObjectDisposedException(nameof(HardwareMonitor));

            if (!isOpen)
            {
                computer.Open();
                isOpen = true;
            }

            string gpuName = string.Empty;
            double? gpuTemperature = null;
            double? gpuHotspot = null;
            double? gpuLoad = null;
            double? gpuFan = null;
            double? gpuClock = null;
            double? cpuTemperature = null;

            foreach (IHardware hardware in computer.Hardware)
            {
                var sensors = new List<ISensor>();
                UpdateAndCollect(hardware, sensors);

                string hardwareType = hardware.HardwareType.ToString();
                if (hardwareType.StartsWith("Gpu", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(gpuName))
                    {
                        gpuName = hardware.Name;
                        gpuTemperature = FindValue(sensors, SensorType.Temperature,
                            "GPU Core", "GPU Temperature", "Edge");
                        gpuHotspot = FindValue(sensors, SensorType.Temperature,
                            "Hot Spot", "Hotspot", "Junction");
                        gpuLoad = FindValue(sensors, SensorType.Load,
                            "GPU Core", "Core", "D3D");
                        gpuFan = FindValue(sensors, SensorType.Fan, "GPU");
                        gpuClock = FindValue(sensors, SensorType.Clock, "GPU Core", "Core");
                    }
                    else if (gpuTemperature is null)
                    {
                        double? alternate = FindValue(sensors, SensorType.Temperature,
                            "GPU Core", "GPU Temperature", "Edge");
                        if (alternate.HasValue)
                        {
                            gpuName = hardware.Name;
                            gpuTemperature = alternate;
                            gpuHotspot = FindValue(sensors, SensorType.Temperature,
                                "Hot Spot", "Hotspot", "Junction");
                            gpuLoad = FindValue(sensors, SensorType.Load,
                                "GPU Core", "Core", "D3D");
                            gpuFan = FindValue(sensors, SensorType.Fan, "GPU");
                            gpuClock = FindValue(sensors, SensorType.Clock, "GPU Core", "Core");
                        }
                    }
                }
                else if (hardwareType.Equals("Cpu", StringComparison.OrdinalIgnoreCase))
                {
                    cpuTemperature = FindValue(sensors, SensorType.Temperature,
                        "CPU Package", "Package", "Tctl", "Tdie", "Core Average");
                    if (cpuTemperature is null)
                    {
                        var coreTemps = sensors
                            .Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue)
                            .Select(s => (double)s.Value!.Value)
                            .ToList();
                        if (coreTemps.Count > 0)
                            cpuTemperature = coreTemps.Max();
                    }
                }
            }

            return new HardwareSnapshot(
                gpuName,
                gpuTemperature,
                gpuHotspot,
                gpuLoad,
                gpuFan,
                gpuClock,
                cpuTemperature);
        }
    }

    private static void UpdateAndCollect(IHardware hardware, List<ISensor> sensors)
    {
        hardware.Update();
        sensors.AddRange(hardware.Sensors);

        foreach (IHardware child in hardware.SubHardware)
            UpdateAndCollect(child, sensors);
    }

    private static double? FindValue(List<ISensor> sensors, SensorType type, params string[] preferredNames)
    {
        var candidates = sensors
            .Where(sensor => sensor.SensorType == type && sensor.Value.HasValue)
            .ToList();

        foreach (string preferredName in preferredNames)
        {
            var match = candidates.FirstOrDefault(sensor =>
                sensor.Name.Contains(preferredName, StringComparison.OrdinalIgnoreCase));
            if (match?.Value is float value)
                return value;
        }

        return candidates.FirstOrDefault()?.Value is float fallback ? fallback : null;
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (isDisposed)
                return;

            isDisposed = true;
            if (isOpen)
            {
                computer.Close();
                isOpen = false;
            }
        }
    }
}

public sealed record HardwareSnapshot(
    string GpuName,
    double? GpuTemperatureC,
    double? GpuHotspotC,
    double? GpuLoadPercent,
    double? GpuFanPercent,
    double? GpuCoreClockMhz,
    double? CpuTemperatureC);
