using System.Collections.Generic;
using RepairCore.Device;

namespace RepairCore.Diagnostics;

public class DiagnosticItem
{
    public string Name { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string Details { get; set; } = string.Empty;
}

public class DiagnosticReport
{
    public bool IsHealthy { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string DeviceName { get; set; } = "Unknown";
    public List<DiagnosticItem> Items { get; set; } = new();

    public static DiagnosticReport Create(DeviceInfo? device)
    {
        if (device is null)
        {
            return new DiagnosticReport
            {
                IsHealthy = false,
                Summary = "No device connected.",
                DeviceName = "Unknown",
                Items =
                {
                    new DiagnosticItem
                    {
                        Name = "Device connection",
                        Passed = false,
                        Details = "No Android device detected."
                    }
                }
            };
        }

        var items = new List<DiagnosticItem>
        {
            new()
            {
                Name = "ADB connection",
                Passed = device.ConnectionState is DeviceConnectionState.Authorized or DeviceConnectionState.Connected,
                Details = device.ConnectionState switch
                {
                    DeviceConnectionState.Authorized => "ADB is connected and authorized.",
                    DeviceConnectionState.Connected => "Device is present but authorization is pending.",
                    DeviceConnectionState.Offline => "Device is offline.",
                    _ => "No active device connection."
                }
            },
            new()
            {
                Name = "Android properties",
                Passed = !string.IsNullOrWhiteSpace(device.AndroidVersion) && device.AndroidVersion != "Unknown",
                Details = string.IsNullOrWhiteSpace(device.AndroidVersion) || device.AndroidVersion == "Unknown"
                    ? "Android OS metadata is unavailable."
                    : $"Android {device.AndroidVersion}"
            },
            new()
            {
                Name = "Device identity",
                Passed = !string.IsNullOrWhiteSpace(device.Model) && device.Model != "Unknown",
                Details = string.IsNullOrWhiteSpace(device.Model) || device.Model == "Unknown"
                    ? "Model information is unavailable."
                    : device.Model
            }
        };

        var isHealthy = items.All(i => i.Passed);

        return new DiagnosticReport
        {
            IsHealthy = isHealthy,
            Summary = isHealthy
                ? $"Diagnostics passed for {device.DisplayName}."
                : $"Diagnostics found issues for {device.DisplayName}.",
            DeviceName = device.DisplayName,
            Items = items
        };
    }
}