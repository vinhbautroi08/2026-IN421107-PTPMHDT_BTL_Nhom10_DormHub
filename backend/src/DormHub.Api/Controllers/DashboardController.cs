using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Dashboard.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/dashboard"), Authorize(Roles = "Admin,Manager")]
public class DashboardController(ISender sender) : ControllerBase
{
    [HttpGet("summary")] public async Task<IActionResult> Summary() => Ok(await sender.Send(new GetDashboardSummaryQuery()));
}
