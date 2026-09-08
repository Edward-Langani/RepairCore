namespace RepairCore.Logging;

public class ActivityLog
{
    private readonly List<string> _entries = new();

    public void Add(string message)
    {
        _entries.Add($"{DateTime.Now:HH:mm:ss} - {message}");
    }

    public IReadOnlyList<string> Entries => _entries;

    public void Clear()
    {
        _entries.Clear();
    }
}