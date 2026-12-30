using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.GatePasses.Commands;
using DormHub.Application.Features.GatePasses.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/gate-passes"), Authorize]
public class GatePassesController(ISender sender) : ControllerBase
{
    [HttpGet("my-qr"), Authorize(Roles = "Student")] public async Task<IActionResult> MyQr() => Ok(await sender.Send(new GetMyGatePassQrQuery()));
    [HttpPost("regenerate"), Authorize(Roles = "Student")] public async Task<IActionResult> Regenerate() => Ok(await sender.Send(new RegenerateGatePassQrCommand()));
    [HttpPost("scan"), Authorize(Roles = "Guard")] public async Task<IActionResult> Scan(ScanGatePassQrCommand c) => Ok(await sender.Send(c));
    [HttpGet("logs")] public async Task<IActionResult> Logs([FromQuery] GetGateAccessLogsQuery q) => Ok(await sender.Send(q));
}
