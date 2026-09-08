namespace RepairCore.Device;

public enum DeviceConnectionState
{
    Disconnected,
    Connected,
    Authorized,
    Offline
}

public class DeviceInfo
{
    public string Manufacturer { get; set; } = "Unknown";
    public string Model { get; set; } = "Unknown";
    public string AndroidVersion { get; set; } = "Unknown";
    public string SerialNumber { get; set; } = "N/A";
    public string Status { get; set; } = "Ready";
    public string BuildId { get; set; } = "Unknown";
    public DeviceConnectionState ConnectionState { get; set; } = DeviceConnectionState.Disconnected;

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Model) ? Manufacturer : $"{Manufacturer} {Model}";

    public override string ToString() => DisplayName;
}