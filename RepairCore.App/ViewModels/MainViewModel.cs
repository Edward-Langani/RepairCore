using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using RepairCore.ADB;
using RepairCore.Diagnostics;
using RepairCore.Device;
using RepairCore.Firmware;

namespace RepairCore.App.ViewModels;

public class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T backingField, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(backingField, value))
        {
            return false;
        }

        backingField = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute is null || _canExecute(parameter);

    public void Execute(object? parameter) => _execute(parameter);

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

public class MainViewModel : ObservableObject
{
    private readonly AdbDeviceService _adbService = new();
    private readonly FirmwareLoader _firmwareLoader = new();
    private DeviceInfo? _selectedDevice;
    private string _discoveryStatus = "Ready";
    private string _selectedDeviceStatus = "No device selected";
    private string _firmwareSummary = "No firmware information available.";
    private ObservableCollection<DiagnosticItem> _diagnostics = new();

    public MainViewModel()
    {
        RefreshDevicesCommand = new RelayCommand(_ => RefreshDevices(), _ => true);
        ConnectDeviceCommand = new RelayCommand(_ => ConnectSelectedDevice(), _ => CanConnect);
        RefreshDeviceCommand = new RelayCommand(_ => RefreshSelectedDevice(), _ => CanRefresh);
        BackupDeviceCommand = new RelayCommand(_ => BackupSelectedDevice(), _ => CanBackup);
        FactoryResetCommand = new RelayCommand(_ => FactoryResetSelectedDevice(), _ => CanFactoryReset);
        ClearSelectionCommand = new RelayCommand(_ => ClearSelection(), _ => true);

        RefreshDevices();
    }

    public ObservableCollection<DeviceInfo> Devices { get; } = new();
    public ObservableCollection<DiagnosticItem> Diagnostics
    {
        get => _diagnostics;
        set => SetProperty(ref _diagnostics, value);
    }

    public DeviceInfo? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (SetProperty(ref _selectedDevice, value))
            {
                UpdateDiagnostics();
                UpdateFirmwareSummary();
                UpdateSelectedDeviceStatus();
                RefreshActionState();
            }
        }
    }

    public string DiscoveryStatus
    {
        get => _discoveryStatus;
        set => SetProperty(ref _discoveryStatus, value);
    }

    public string SelectedDeviceStatus
    {
        get => _selectedDeviceStatus;
        set => SetProperty(ref _selectedDeviceStatus, value);
    }

    public string FirmwareSummary
    {
        get => _firmwareSummary;
        set => SetProperty(ref _firmwareSummary, value);
    }

    public bool CanConnect => SelectedDevice is not null && SelectedDevice.ConnectionState is DeviceConnectionState.Connected or DeviceConnectionState.Offline;
    public bool CanRefresh => SelectedDevice is not null;
    public bool CanBackup => SelectedDevice is not null && SelectedDevice.ConnectionState == DeviceConnectionState.Authorized;
    public bool CanFactoryReset => SelectedDevice is not null && SelectedDevice.ConnectionState == DeviceConnectionState.Authorized;

    public ICommand RefreshDevicesCommand { get; }
    public ICommand ConnectDeviceCommand { get; }
    public ICommand RefreshDeviceCommand { get; }
    public ICommand BackupDeviceCommand { get; }
    public ICommand FactoryResetCommand { get; }
    public ICommand ClearSelectionCommand { get; }

    public void RefreshDevices()
    {
        Devices.Clear();

        var connected = _adbService.GetConnectedDevices();
        foreach (var device in connected)
        {
            Devices.Add(device);
        }

        if (Devices.Count == 0)
        {
            DiscoveryStatus = _adbService.IsAvailable
                ? "ADB found, but no devices are connected."
                : "ADB not detected on this machine.";
            SelectedDevice = null;
            return;
        }

        DiscoveryStatus = $"Discovered {Devices.Count} device(s).";
        SelectedDevice = Devices[0];
    }

    public void ConnectSelectedDevice()
    {
        if (SelectedDevice is null)
        {
            return;
        }

        SelectedDevice.ConnectionState = DeviceConnectionState.Authorized;
        SelectedDevice.Status = "Ready for servicing";
        UpdateDiagnostics();
        UpdateSelectedDeviceStatus();
        RefreshActionState();
    }

    public void RefreshSelectedDevice()
    {
        if (SelectedDevice is null)
        {
            return;
        }

        _adbService.PopulateDeviceDetails(SelectedDevice);
        SelectedDevice.ConnectionState = SelectedDevice.ConnectionState == DeviceConnectionState.Connected
            ? DeviceConnectionState.Authorized
            : SelectedDevice.ConnectionState;

        UpdateDiagnostics();
        UpdateSelectedDeviceStatus();
        UpdateFirmwareSummary();
        DiscoveryStatus = $"Refreshed {SelectedDevice.DisplayName}.";
    }

    public void BackupSelectedDevice()
    {
        if (SelectedDevice is null)
        {
            return;
        }

        SelectedDevice.Status = "Backup prepared";
        DiscoveryStatus = $"Backup requested for {SelectedDevice.DisplayName}.";
        UpdateSelectedDeviceStatus();
    }

    public void FactoryResetSelectedDevice()
    {
        if (SelectedDevice is null)
        {
            return;
        }

        SelectedDevice.Status = "Factory reset gated";
        DiscoveryStatus = $"Factory reset action is gated for {SelectedDevice.DisplayName}.";
        UpdateSelectedDeviceStatus();
    }

    public void ClearSelection()
    {
        Devices.Clear();
        SelectedDevice = null;
        DiscoveryStatus = "Device list cleared.";
        Diagnostics = new ObservableCollection<DiagnosticItem>();
        FirmwareSummary = "No firmware information available.";
        SelectedDeviceStatus = "No device selected";
    }

    private void UpdateDiagnostics()
    {
        var report = DiagnosticReport.Create(SelectedDevice);
        Diagnostics = new ObservableCollection<DiagnosticItem>(report.Items);
    }

    private void UpdateFirmwareSummary()
    {
        if (SelectedDevice is null)
        {
            FirmwareSummary = "No firmware information available.";
            return;
        }

        var firmware = _firmwareLoader.Load(SelectedDevice);
        FirmwareSummary =
            $"Version: {firmware.Version} | Build: {firmware.Build} | Channel: {firmware.Channel}";
    }

    private void UpdateSelectedDeviceStatus()
    {
        SelectedDeviceStatus = SelectedDevice is null
            ? "No device selected"
            : SelectedDevice.Status;
    }

    private void RefreshActionState()
    {
        ((RelayCommand)ConnectDeviceCommand).RaiseCanExecuteChanged();
        ((RelayCommand)RefreshDeviceCommand).RaiseCanExecuteChanged();
        ((RelayCommand)BackupDeviceCommand).RaiseCanExecuteChanged();
        ((RelayCommand)FactoryResetCommand).RaiseCanExecuteChanged();
    }
}