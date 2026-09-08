namespace RepairCore.Core;

public enum ServiceStatus
{
    Success,
    Warning,
    Error
}

public class ServiceResult
{
    public ServiceStatus Status { get; set; } = ServiceStatus.Success;
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
}