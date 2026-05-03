using PlcHeartbeat.Api.Models;

namespace PlcHeartbeat.Api.Services;

/// <summary>
/// Latest PLC read snapshot for API responses (thread-safe).
/// </summary>
public sealed class HeartbeatStateHolder
{
    private HeartbeatDto _current = new(
        Connected: false,
        HeartbeatRaw: null,
        HeartbeatIsAlive: false,
        LastReadUtc: null,
        Error: null);

    public HeartbeatDto Snapshot => _current;

    public void SetOk(short heartbeatRaw, DateTimeOffset lastReadUtc)
    {
        var isAlive = heartbeatRaw != 0;
        _current = new HeartbeatDto(
            Connected: true,
            HeartbeatRaw: heartbeatRaw,
            HeartbeatIsAlive: isAlive,
            LastReadUtc: lastReadUtc.UtcDateTime.ToString("o"),
            Error: null);
    }

    public void SetDisconnected(string? error)
    {
        var prev = _current;
        _current = new HeartbeatDto(
            Connected: false,
            HeartbeatRaw: prev.HeartbeatRaw,
            HeartbeatIsAlive: false,
            LastReadUtc: prev.LastReadUtc,
            Error: error);
    }
}
