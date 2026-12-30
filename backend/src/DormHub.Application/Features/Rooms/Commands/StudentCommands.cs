namespace DormHub.Application.Features.Rooms.Commands;

public record CreateStudentCommand(string StudentCode, string FullName, GenderType Gender, string Faculty, string Phone, string CitizenId, string Password) : ICommand<Guid>;
public record UpdateStudentCommand(Guid Id, string FullName, string Faculty, string Phone, string CitizenId) : ICommand<bool>;
public record DeleteStudentCommand(Guid Id) : ICommand<bool>;

public class CreateStudentCommandValidator : AbstractValidator<CreateStudentCommand>
{
    public CreateStudentCommandValidator()
    {
        RuleFor(x => x.StudentCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Gender).IsInEnum().NotEqual(GenderType.Mixed);
        RuleFor(x => x.Phone).Matches(@"^0\d{9}$");
        RuleFor(x => x.CitizenId).Matches(@"^\d{12}$");
        RuleFor(x => x.Password).MinimumLength(8);
    }
}

/// <summary>Creates the profile and its login (username = student code).</summary>
public class CreateStudentCommandHandler(IApplicationDbContext db, IPasswordHasher hasher) : IRequestHandler<CreateStudentCommand, Guid>
{
    public async Task<Guid> Handle(CreateStudentCommand r, CancellationToken ct)
    {
        if (await db.Students.AnyAsync(s => s.StudentCode == r.StudentCode, ct) || await db.Users.AnyAsync(u => u.Username == r.StudentCode, ct))
            throw new DomainException("DUPLICATE_STUDENT_CODE", "Student code already exists.", 409);
        var user = new User { Username = r.StudentCode, PasswordHash = hasher.Hash(r.Password), FullName = r.FullName, Role = RoleType.Student };
        var student = new Student
        {
            UserId = user.Id, StudentCode = r.StudentCode, FullName = r.FullName, Gender = r.Gender,
            Faculty = r.Faculty, Phone = r.Phone, CitizenId = r.CitizenId
        };
        db.Users.Add(user);
        db.Students.Add(student);
        await db.SaveChangesAsync(ct);
        return student.Id;
    }
}

public class UpdateStudentCommandHandler(IApplicationDbContext db) : IRequestHandler<UpdateStudentCommand, bool>
{
    public async Task<bool> Handle(UpdateStudentCommand r, CancellationToken ct)
    {
        var s = await db.Students.FirstOrDefaultAsync(x => x.Id == r.Id, ct) ?? throw new NotFoundException("Student");
        (s.FullName, s.Faculty, s.Phone, s.CitizenId) = (r.FullName, r.Faculty, r.Phone, r.CitizenId);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public class DeleteStudentCommandHandler(IApplicationDbContext db) : IRequestHandler<DeleteStudentCommand, bool>
{
    public async Task<bool> Handle(DeleteStudentCommand r, CancellationToken ct)
    {
        var s = await db.Students.FirstOrDefaultAsync(x => x.Id == r.Id, ct) ?? throw new NotFoundException("Student");
        if (await db.Contracts.AnyAsync(c => c.StudentId == r.Id, ct))
            throw new DomainException("STUDENT_HAS_CONTRACTS", "A student with contracts cannot be deleted.", 409);
        db.Students.Remove(s);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == s.UserId, ct);
        if (user is not null) db.Users.Remove(user);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
