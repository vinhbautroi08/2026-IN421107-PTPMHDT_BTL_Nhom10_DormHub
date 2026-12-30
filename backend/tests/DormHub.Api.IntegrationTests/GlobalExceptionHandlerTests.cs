using System.Text.Json;
using DormHub.Api.Middleware;
using DormHub.Domain.Common;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
namespace DormHub.Api.IntegrationTests;

/// <summary>Needs no database or Docker: the handler is exercised directly.</summary>
public class GlobalExceptionHandlerTests
{
    public static TheoryData<Exception, int, string> Cases => new()
    {
        { new DomainException("QR_PASSBACK_VIOLATION", "Too fast.", 429), 429, "QR_PASSBACK_VIOLATION" },
        { new RoomCapacityExceededException("101", 1), 409, "ROOM_CAPACITY_EXCEEDED" },
        { new NotFoundException("Room"), 404, "NOT_FOUND" },
        { new ValidationException([new ValidationFailure("Name", "Name is required")]), 400, "VALIDATION_FAILED" },
        { new DbUpdateConcurrencyException(), 409, "CONCURRENCY_CONFLICT" },
        { new InvalidOperationException("db password is hunter2"), 500, "INTERNAL_ERROR" },
    };

    private static async Task<(HttpContext Http, JsonElement Body)> HandleAsync(Exception exception)
    {
        var http = new DefaultHttpContext { RequestServices = new ServiceCollection().BuildServiceProvider() };
        http.Request.Path = "/api/v1/test";
        http.Response.Body = new MemoryStream();
        var handled = await new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance).TryHandleAsync(http, exception, default);
        handled.Should().BeTrue();
        http.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(http.Response.Body);
        return (http, doc.RootElement.Clone());
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task TryHandleAsync_MapsExceptionToStatusAndErrorCode(Exception exception, int status, string code)
    {
        var (http, body) = await HandleAsync(exception);
        http.Response.StatusCode.Should().Be(status);
        http.Response.ContentType.Should().StartWith("application/problem+json");
        body.GetProperty("errorCode").GetString().Should().Be(code);
        body.GetProperty("status").GetInt32().Should().Be(status);
        body.GetProperty("instance").GetString().Should().Be("/api/v1/test");
    }

    [Fact]
    public async Task TryHandleAsync_ForValidationErrors_ListsMessagesPerField()
    {
        var (_, body) = await HandleAsync(new ValidationException([new ValidationFailure("Name", "Name is required")]));
        body.GetProperty("errors").GetProperty("Name")[0].GetString().Should().Be("Name is required");
    }

    [Fact]
    public async Task TryHandleAsync_ForUnexpectedErrors_DoesNotLeakTheMessage()
    {
        var (_, body) = await HandleAsync(new InvalidOperationException("db password is hunter2"));
        body.GetRawText().Should().NotContain("hunter2");
    }
}
