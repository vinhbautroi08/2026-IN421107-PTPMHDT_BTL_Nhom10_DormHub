namespace DormHub.Domain.Common;

public class DomainException(string errorCode, string message, int status = 400) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
    public int Status { get; } = status;
}

public sealed class RoomCapacityExceededException(string room, int capacity)
    : DomainException("ROOM_CAPACITY_EXCEEDED", $"Room {room} cannot accept more students (capacity {capacity}).", 409);

public sealed class NotFoundException(string entity) : DomainException("NOT_FOUND", $"{entity} was not found.", 404);
