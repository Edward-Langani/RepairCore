using RepairCore.Device;

namespace RepairCore.Firmware;

public class FirmwareLoader
{
    public FirmwareInfo Load(DeviceInfo? device)
    {
        if (device is null)
        {
            return new FirmwareInfo
            {
                Version = "Unknown",
                Build = "Unknown",
                Channel = "Stable",
                Notes = "No device connected."
            };
        }

        return new FirmwareInfo
        {
            Version = string.IsNullOrWhiteSpace(device.AndroidVersion) ? "Unknown" : device.AndroidVersion,
            Build = string.IsNullOrWhiteSpace(device.BuildId) ? "Unknown" : device.BuildId,
            Channel = "Stable",
            Notes = $"Firmware details for {device.DisplayName}."
        };
    }
}