using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Auth.Commands;
using DormHub.Application.Features.Auth.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/audit-logs"), Authorize(Roles = "Admin")]
public class AuditLogsController(ISender sender) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get([FromQuery] GetAuditLogsQuery q) => Ok(await sender.Send(q));
}
