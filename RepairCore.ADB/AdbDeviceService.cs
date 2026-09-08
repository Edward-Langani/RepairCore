using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using RepairCore.Device;

namespace RepairCore.ADB;

public class AdbDeviceService
{
    private readonly string _adbExecutablePath;

    public AdbDeviceService(string? adbExecutablePath = null)
    {
        _adbExecutablePath = adbExecutablePath ?? ResolveAdbPath();
    }

    public bool IsAvailable => File.Exists(_adbExecutablePath);

    public IReadOnlyList<DeviceInfo> GetConnectedDevices()
    {
        if (!IsAvailable)
        {
            return Array.Empty<DeviceInfo>();
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _adbExecutablePath,
                Arguments = "devices -l",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return Array.Empty<DeviceInfo>();
            }

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0 && !string.IsNullOrWhiteSpace(error))
            {
                return Array.Empty<DeviceInfo>();
            }

            var devices = new List<DeviceInfo>();
            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines.Skip(1))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) ||
                    trimmed.StartsWith("List of devices attached", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                {
                    continue;
                }

                var serial = parts[0];
                var state = parts[1];
                var device = new DeviceInfo
                {
                    SerialNumber = serial,
                    Manufacturer = "Android",
                    Model = "Unknown",
                    AndroidVersion = "Unknown",
                    Status = "Connected",
                    ConnectionState = state switch
                    {
                        "device" => DeviceConnectionState.Authorized,
                        "offline" => DeviceConnectionState.Offline,
                        "unauthorized" => DeviceConnectionState.Connected,
                        _ => DeviceConnectionState.Disconnected
                    }
                };

                if (device.ConnectionState == DeviceConnectionState.Authorized)
                {
                    PopulateDeviceDetails(device);
                }

                devices.Add(device);
            }

            return devices;
        }
        catch
        {
            return Array.Empty<DeviceInfo>();
        }
    }

    public void PopulateDeviceDetails(DeviceInfo device)
    {
        try
        {
            var model = RunShellCommand(device.SerialNumber, "getprop ro.product.model");
            var manufacturer = RunShellCommand(device.SerialNumber, "getprop ro.product.manufacturer");
            var androidVersion = RunShellCommand(device.SerialNumber, "getprop ro.build.version.release");
            var sdk = RunShellCommand(device.SerialNumber, "getprop ro.build.version.sdk");
            var buildId = RunShellCommand(device.SerialNumber, "getprop ro.build.id");

            device.Model = string.IsNullOrWhiteSpace(model) ? "Unknown" : model.Trim();
            device.Manufacturer = string.IsNullOrWhiteSpace(manufacturer) ? "Android" : manufacturer.Trim();
            device.AndroidVersion = string.IsNullOrWhiteSpace(androidVersion) ? "Unknown" : androidVersion.Trim();
            device.Status = string.IsNullOrWhiteSpace(sdk) ? "Connected" : $"API {sdk.Trim()}";
            device.BuildId = string.IsNullOrWhiteSpace(buildId) ? "Unknown" : buildId.Trim();
        }
        catch
        {
            device.Status = "Connected";
        }
    }

    private string RunShellCommand(string serial, string property)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _adbExecutablePath,
            Arguments = $"-s {serial} shell {property}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            return string.Empty;
        }

        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return process.ExitCode == 0 ? output.Trim() : string.Empty;
    }

    private static string ResolveAdbPath()
    {
        var candidates = new[]
        {
            "adb",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Android", "platform-tools", "adb.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Android", "platform-tools", "adb.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android", "Sdk", "platform-tools", "adb.exe")
        };

        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
            {
                return candidate;
            }
        }

        return "adb";
    }
}