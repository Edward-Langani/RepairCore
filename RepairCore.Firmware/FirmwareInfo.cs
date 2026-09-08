namespace RepairCore.Firmware;

public class FirmwareInfo
{
    public string Version { get; set; } = "Unknown";
    public string Build { get; set; } = "Unknown";
    public string Channel { get; set; } = "Stable";
    public string Notes { get; set; } = "No firmware information available.";
}