using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Rooms.Commands;
using DormHub.Application.Features.Rooms.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/rooms"), Authorize(Roles = "Admin,Manager,Student")]
public class RoomsController(ISender sender) : ControllerBase
{
    [HttpGet("available")] public async Task<IActionResult> Available([FromQuery] GetAvailableRoomsQuery q) => Ok(await sender.Send(q));
    [HttpGet("{id:guid}")] public async Task<IActionResult> Detail(Guid id) => Ok(await sender.Send(new GetRoomDetailQuery(id)));
    [HttpPost, Authorize(Roles = "Admin")] public async Task<IActionResult> Create(CreateRoomCommand c) => Ok(await sender.Send(c));
    [HttpPut("{id:guid}"), Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Update(Guid id, UpdateRoomCommand c) => Ok(await sender.Send(c with { Id = id }));
    [HttpPatch("{id:guid}/status"), Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Status(Guid id, UpdateRoomStatusCommand c) => Ok(await sender.Send(c with { Id = id }));
    [HttpDelete("{id:guid}"), Authorize(Roles = "Admin")] public async Task<IActionResult> Delete(Guid id) => Ok(await sender.Send(new DeleteRoomCommand(id)));
}
