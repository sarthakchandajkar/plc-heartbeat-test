namespace PlcHeartbeat.Api.Options;

public sealed class PlcOptions
{
    public const string SectionName = "Plc";

    public string Ip { get; set; } = "192.168.0.71";
    public short Rack { get; set; }
    public short Slot { get; set; } = 1;
    public int DbNumber { get; set; } = 1;
    /// <summary>Byte offset for DBW (e.g. 6 for DB1.DBW6).</summary>
    public int DbWordByteOffset { get; set; } = 6;
    public double PollSeconds { get; set; } = 1.0;
    /// <summary>S7.Net CpuType name, e.g. S71200, S71500.</summary>
    public string CpuType { get; set; } = "S71200";
}
