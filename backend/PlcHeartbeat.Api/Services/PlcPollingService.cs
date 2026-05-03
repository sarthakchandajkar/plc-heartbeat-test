using Microsoft.Extensions.Options;
using PlcHeartbeat.Api.Options;
using S7.Net;

namespace PlcHeartbeat.Api.Services;

public sealed class PlcPollingService : BackgroundService
{
    private readonly PlcOptions _options;
    private readonly HeartbeatStateHolder _state;
    private readonly ILogger<PlcPollingService> _logger;

    public PlcPollingService(
        IOptions<PlcOptions> options,
        HeartbeatStateHolder state,
        ILogger<PlcPollingService> logger)
    {
        _options = options.Value;
        _state = state;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                PollOnce();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "PLC poll failed");
                _state.SetDisconnected(ex.Message);
            }

            var delayMs = (int)Math.Clamp(_options.PollSeconds * 1000.0, 50.0, 600_000.0);
            try
            {
                await Task.Delay(delayMs, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private void PollOnce()
    {
        if (!Enum.TryParse<CpuType>(_options.CpuType, ignoreCase: true, out var cpuType))
        {
            _state.SetDisconnected($"Invalid CpuType: {_options.CpuType}");
            return;
        }

        using var plc = new Plc(cpuType, _options.Ip, _options.Rack, _options.Slot);
        plc.Open();
        var raw = plc.Read(
            DataType.DataBlock,
            _options.DbNumber,
            _options.DbWordByteOffset,
            VarType.Word,
            varCount: 1);

        var unsigned = raw is ushort u ? u : Convert.ToUInt16(raw);
        var heartbeatRaw = unchecked((short)unsigned);

        _state.SetOk(heartbeatRaw, DateTimeOffset.UtcNow);
    }
}
