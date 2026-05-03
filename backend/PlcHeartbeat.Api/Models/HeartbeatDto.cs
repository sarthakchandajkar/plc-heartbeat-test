namespace PlcHeartbeat.Api.Models;

public sealed record HeartbeatDto(
    bool Connected,
    int? HeartbeatRaw,
    bool HeartbeatIsAlive,
    string? LastReadUtc,
    string? Error);
