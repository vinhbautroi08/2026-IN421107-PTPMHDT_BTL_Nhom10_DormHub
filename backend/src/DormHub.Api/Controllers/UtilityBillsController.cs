using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DormHub.Application.Features.Utilities.Commands;
using DormHub.Application.Features.Utilities.Queries;
namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1"), Authorize]
public class UtilityBillsController(ISender sender) : ControllerBase
{
    private const string Staff = "Admin,Manager";
    [HttpGet("tariffs"), Authorize(Roles = Staff)] public async Task<IActionResult> Tariffs() => Ok(await sender.Send(new GetTariffRatesQuery()));
    [HttpPut("tariffs"), Authorize(Roles = Staff)] public async Task<IActionResult> Upsert(UpsertTariffRateCommand c) => Ok(await sender.Send(c));
    [HttpGet("utility-readings"), Authorize(Roles = Staff)] public async Task<IActionResult> Readings([FromQuery] GetMeterReadingsQuery q) => Ok(await sender.Send(q));
    [HttpPost("utility-readings"), Authorize(Roles = Staff)] public async Task<IActionResult> Record(RecordMeterReadingCommand c) => Ok(await sender.Send(c));
    [HttpGet("utility-bills"), Authorize(Roles = Staff)] public async Task<IActionResult> Bills([FromQuery] GetUtilityBillsQuery q) => Ok(await sender.Send(q));
    [HttpGet("utility-bills/my"), Authorize(Roles = "Student")] public async Task<IActionResult> Mine([FromQuery] GetMyUtilityBillsQuery q) => Ok(await sender.Send(q));
    [HttpPost("utility-bills/generate"), Authorize(Roles = Staff)] public async Task<IActionResult> Generate(GenerateUtilityBillsCommand c) => Ok(await sender.Send(c));
    [HttpPost("utility-bills/{id:guid}/payments"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Pay(Guid id, RecordPaymentCommand c) => Ok(new { receiptNo = await sender.Send(c with { BillId = id }) });
    [HttpGet("utility-bills/{id:guid}/receipt-pdf"), Authorize(Roles = "Admin,Manager,Student")]
    public async Task<IActionResult> Pdf(Guid id)
    {
        var file = await sender.Send(new GetBillReceiptPdfQuery(id));
        return File(file.Content, "application/pdf", file.FileName);
    }
}
