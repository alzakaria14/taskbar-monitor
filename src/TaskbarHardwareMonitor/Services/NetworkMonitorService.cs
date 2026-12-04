using System.Diagnostics;
using System.Net.NetworkInformation;
using TaskbarHardwareMonitor.Core;

namespace TaskbarHardwareMonitor.Services;

public sealed record NetworkAdapterChoice(string Id, string Name);

public sealed class NetworkMonitorService
{
    private readonly NetworkSpeedSampler _sampler = new();
    private long _lastSampleTimestamp;

    public static IReadOnlyList<NetworkAdapterChoice> Adapters() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(IsSupported)
        .Select(adapter => new NetworkAdapterChoice(adapter.Id, adapter.Name))
        .OrderBy(adapter => adapter.Name)
        .ToArray();

    public NetworkReading Read(string selectedAdapter)
    {
        var counters = new List<NetworkCounter>();
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces().Where(IsSupported))
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                (!string.IsNullOrEmpty(selectedAdapter) && adapter.Id != selectedAdapter)) continue;
            try
            {
                var statistics = adapter.GetIPv4Statistics();
                counters.Add(new NetworkCounter(adapter.Id, statistics.BytesReceived, statistics.BytesSent));
            }
            catch (NetworkInformationException) { }
        }

        var now = Stopwatch.GetTimestamp();
        var elapsed = _lastSampleTimestamp == 0 ? 0 : (now - _lastSampleTimestamp) / (double)Stopwatch.Frequency;
        _lastSampleTimestamp = now;
        return _sampler.Sample(counters, elapsed, selectedAdapter);
    }

    private static bool IsSupported(NetworkInterface adapter) =>
        adapter.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel);
}
