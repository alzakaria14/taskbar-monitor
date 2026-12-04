namespace TaskbarHardwareMonitor.Core;

public readonly record struct NetworkCounter(string Id, long ReceivedBytes, long SentBytes);
public readonly record struct NetworkReading(double? DownloadBytesPerSecond, double? UploadBytesPerSecond);

public sealed class NetworkSpeedSampler
{
    private Dictionary<string, NetworkCounter> _previous = new();
    private string _selectedAdapter = "";

    public NetworkReading Sample(IEnumerable<NetworkCounter> counters, double elapsedSeconds, string selectedAdapter)
    {
        var current = counters.ToDictionary(counter => counter.Id);
        if (_selectedAdapter != selectedAdapter || _previous.Count == 0)
        {
            _selectedAdapter = selectedAdapter;
            _previous = current;
            return default;
        }

        double received = 0;
        double sent = 0;
        var matched = 0;
        foreach (var (id, counter) in current)
        {
            if (!_previous.TryGetValue(id, out var previous)) continue;
            var down = counter.ReceivedBytes - previous.ReceivedBytes;
            var up = counter.SentBytes - previous.SentBytes;
            if (down < 0 || up < 0) continue;
            received += down;
            sent += up;
            matched++;
        }
        _previous = current;
        return matched == 0 || !double.IsFinite(elapsedSeconds) || elapsedSeconds <= 0
            ? default
            : new NetworkReading(received / elapsedSeconds, sent / elapsedSeconds);
    }
}
