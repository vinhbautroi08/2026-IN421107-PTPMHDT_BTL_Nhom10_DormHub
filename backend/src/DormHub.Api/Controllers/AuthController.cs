using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Auth.Commands;
using DormHub.Application.Features.Auth.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/auth")]
public class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous] public async Task<IActionResult> Login(LoginCommand c) => Ok(await sender.Send(c));
    [HttpPost("refresh"), AllowAnonymous] public async Task<IActionResult> Refresh(RefreshTokenCommand c) => Ok(await sender.Send(c));
    [HttpPost("logout"), AllowAnonymous] public async Task<IActionResult> Logout(LogoutCommand c) => Ok(await sender.Send(c));
    [HttpGet("me"), Authorize] public async Task<IActionResult> Me() => Ok(await sender.Send(new GetCurrentUserQuery()));
}
