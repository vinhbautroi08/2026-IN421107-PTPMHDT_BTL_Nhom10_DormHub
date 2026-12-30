using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Auth.Commands;
using DormHub.Application.Features.Auth.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/users"), Authorize(Roles = "Admin")]
public class UsersController(ISender sender) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get([FromQuery] GetUsersQuery q) => Ok(await sender.Send(q));
    [HttpPost] public async Task<IActionResult> Create(CreateUserCommand c) => Ok(await sender.Send(c));
    [HttpPatch("{id:guid}/toggle-lock")] public async Task<IActionResult> Toggle(Guid id) => Ok(await sender.Send(new ToggleUserLockCommand(id)));
}
