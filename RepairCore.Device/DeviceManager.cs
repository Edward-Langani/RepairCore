namespace RepairCore.Device;

public class DeviceManager
{
    public DeviceInfo? CurrentDevice { get; private set; }

    public event EventHandler<DeviceInfo?>? DeviceChanged;

    public void SetDevice(DeviceInfo? device)
    {
        CurrentDevice = device;
        DeviceChanged?.Invoke(this, device);
    }

    public void ClearDevice()
    {
        SetDevice(null);
    }
}