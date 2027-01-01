using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace DormHub.Api.IntegrationTests;

internal static class ApiHelpers
{
    public static async Task<JsonElement> GetJsonAsync(this HttpClient client, string url) =>
        await client.GetFromJsonAsync<JsonElement>(url);

    public static async Task<string?> ErrorCodeAsync(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString();

    public static async Task<Guid> StudentIdAsync(this HttpClient admin, string code) =>
        (await admin.GetJsonAsync("/api/v1/students?page=1&pageSize=100")).GetProperty("items").EnumerateArray()
            .Single(s => s.GetProperty("studentCode").GetString() == code).GetProperty("id").GetGuid();

    public static async Task<Guid> RoomIdAsync(this HttpClient admin, string number, string gender) =>
        (await admin.GetJsonAsync("/api/v1/rooms/available?includeAll=true&page=1&pageSize=100")).GetProperty("items").EnumerateArray()
            .Single(r => r.GetProperty("roomNumber").GetString() == number && r.GetProperty("genderType").GetString() == gender)
            .GetProperty("id").GetGuid();

    public static object Contract(Guid studentId, Guid roomId) => new
    {
        studentId, roomId,
        startDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
        endDate = DateTime.UtcNow.AddMonths(6).ToString("yyyy-MM-dd"),
        depositAmount = 0
    };
}

// Each class gets its own ApiFactory, so its own fresh PostgreSQL container: no shared state between classes.

public class RoomCapacityApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task CreateContract_IntoFullRoom_Returns409()
    {
        var admin = await factory.LoginAsync("admin");
        var student = await admin.StudentIdAsync("SV0002");
        var fullRoom = await admin.RoomIdAsync("101", "Male");

        var response = await admin.PostAsJsonAsync("/api/v1/contracts", ApiHelpers.Contract(student, fullRoom));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ErrorCodeAsync()).Should().Be("ROOM_CAPACITY_EXCEEDED");
    }
}

public class LastBedConcurrencyApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task TwoRequestsForTheLastBed_OnlyOneSucceeds()
    {
        var admin = await factory.LoginAsync("admin");
        var building = (await admin.GetJsonAsync("/api/v1/buildings")).EnumerateArray()
            .Single(b => b.GetProperty("code").GetString() == "A").GetProperty("id").GetGuid();
        var create = await admin.PostAsJsonAsync("/api/v1/rooms",
            new { buildingId = building, roomNumber = "999", maxCapacity = 1, genderType = "Male", monthlyRentFee = 100000 });
        create.EnsureSuccessStatusCode();
        var room = await create.Content.ReadFromJsonAsync<Guid>();
        var newStudent = await admin.PostAsJsonAsync("/api/v1/students", new
        {
            studentCode = "SV0100", fullName = "Test Student", gender = "Male", faculty = "IT",
            phone = "0900000001", citizenId = "087000000001", password = "Dorm@123"
        });
        newStudent.EnsureSuccessStatusCode();
        var first = await admin.StudentIdAsync("SV0002");
        var second = await admin.StudentIdAsync("SV0100");

        var responses = await Task.WhenAll(
            admin.PostAsJsonAsync("/api/v1/contracts", ApiHelpers.Contract(first, room)),
            admin.PostAsJsonAsync("/api/v1/contracts", ApiHelpers.Contract(second, room)));

        responses.Select(r => r.StatusCode).Should().BeEquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict });
        var detail = await admin.GetJsonAsync($"/api/v1/rooms/{room}");
        detail.GetProperty("currentOccupancy").GetInt32().Should().Be(1); // BR-01 holds on real PostgreSQL
    }
}

public class TransferApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Transfer_FailsCleanly_ThenSucceedsAndRevokesTheOldQr()
    {
        var admin = await factory.LoginAsync("admin");
        var student = await factory.LoginAsync("student");
        var guard = await factory.LoginAsync("guard");
        var oldToken = (await student.GetJsonAsync("/api/v1/gate-passes/my-qr")).GetProperty("token").GetString();
        var contract = (await admin.GetJsonAsync("/api/v1/contracts?page=1&pageSize=10")).GetProperty("items")[0];
        var contractId = contract.GetProperty("id").GetGuid();
        var oldRoom = contract.GetProperty("roomId").GetGuid();

        // failed transfer: nothing may change
        var female = await admin.RoomIdAsync("101", "Female");
        var failed = await admin.PostAsJsonAsync($"/api/v1/contracts/{contractId}/transfer", new { targetRoomId = female });
        failed.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await admin.GetJsonAsync($"/api/v1/contracts/{contractId}")).GetProperty("roomId").GetGuid().Should().Be(oldRoom);
        (await admin.GetJsonAsync($"/api/v1/rooms/{oldRoom}")).GetProperty("currentOccupancy").GetInt32().Should().Be(1);

        // successful transfer
        var target = await admin.RoomIdAsync("204", "Male");
        (await admin.PostAsJsonAsync($"/api/v1/contracts/{contractId}/transfer", new { targetRoomId = target }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var rejected = await guard.PostAsJsonAsync("/api/v1/gate-passes/scan", new { token = oldToken, direction = "In" });
        rejected.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await rejected.ErrorCodeAsync()).Should().Be("QR_EXPIRED_OR_REVOKED");

        var newToken = (await student.GetJsonAsync("/api/v1/gate-passes/my-qr")).GetProperty("token").GetString();
        (await guard.PostAsJsonAsync("/api/v1/gate-passes/scan", new { token = newToken, direction = "In" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
