using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Contracts.Commands;
using DormHub.Application.Features.Contracts.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/contracts"), Authorize]
public class ContractsController(ISender sender) : ControllerBase
{
    private const string Staff = "Admin,Manager";
    [HttpGet, Authorize(Roles = Staff)] public async Task<IActionResult> Get([FromQuery] GetContractsQuery q) => Ok(await sender.Send(q));
    [HttpGet("my"), Authorize(Roles = "Student")] public async Task<IActionResult> My() => Ok(await sender.Send(new GetMyActiveContractQuery()));
    [HttpGet("{id:guid}"), Authorize(Roles = "Admin,Manager,Student")] public async Task<IActionResult> ById(Guid id) => Ok(await sender.Send(new GetContractByIdQuery(id)));
    [HttpPost, Authorize(Roles = Staff)] public async Task<IActionResult> Create(CreateContractCommand c) => Ok(await sender.Send(c));
    [HttpPost("{id:guid}/transfer"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Transfer(Guid id, TransferRoomCommand c) => Ok(await sender.Send(c with { ContractId = id }));
    [HttpPatch("{id:guid}/renew"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Renew(Guid id, RenewContractCommand c) => Ok(await sender.Send(c with { ContractId = id }));
    [HttpPatch("{id:guid}/terminate"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Terminate(Guid id, TerminateContractCommand c) => Ok(await sender.Send(c with { ContractId = id }));
}
