using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Rooms.Commands;
using DormHub.Application.Features.Rooms.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/students"), Authorize(Roles = "Admin,Manager")]
public class StudentsController(ISender sender) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get([FromQuery] GetStudentsQuery q) => Ok(await sender.Send(q));
    [HttpPost] public async Task<IActionResult> Create(CreateStudentCommand c) => Ok(await sender.Send(c));
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id, UpdateStudentCommand c) => Ok(await sender.Send(c with { Id = id }));
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id) => Ok(await sender.Send(new DeleteStudentCommand(id)));
}
