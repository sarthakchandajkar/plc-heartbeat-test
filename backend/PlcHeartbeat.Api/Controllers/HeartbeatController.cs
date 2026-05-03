using Microsoft.AspNetCore.Mvc;
using PlcHeartbeat.Api.Models;
using PlcHeartbeat.Api.Services;

namespace PlcHeartbeat.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HeartbeatController : ControllerBase
{
    private readonly HeartbeatStateHolder _state;

    public HeartbeatController(HeartbeatStateHolder state)
    {
        _state = state;
    }

    [HttpGet]
    [ProducesResponseType(typeof(HeartbeatDto), StatusCodes.Status200OK)]
    public ActionResult<HeartbeatDto> Get()
    {
        return Ok(_state.Snapshot);
    }
}
