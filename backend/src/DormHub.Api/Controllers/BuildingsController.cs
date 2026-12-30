using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Buildings.Commands;
using DormHub.Application.Features.Buildings.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/buildings"), Authorize]
public class BuildingsController(ISender sender) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get() => Ok(await sender.Send(new GetBuildingsQuery()));
    [HttpPost, Authorize(Roles = "Admin")] public async Task<IActionResult> Create(CreateBuildingCommand c) => Ok(await sender.Send(c));
    [HttpPut("{id:guid}"), Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Update(Guid id, UpdateBuildingCommand c) => Ok(await sender.Send(c with { Id = id }));
    [HttpDelete("{id:guid}"), Authorize(Roles = "Admin")] public async Task<IActionResult> Delete(Guid id) => Ok(await sender.Send(new DeleteBuildingCommand(id)));
}
