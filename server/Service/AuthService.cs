using System.ComponentModel.DataAnnotations;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;

namespace Service;

public class AuthService(HolidayDb db, IPasswordHasher hasher, ITokenService tokens, IDateTimeProvider clock)
{
    public async Task<LoginResponse> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new ValidationException("Email and password are required");

        var email = request.Email.Trim().ToLower();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // nafs el jawab lal email el ghalat wel password el ghalat, ashan ma nkshef meen mawjud
        if (user == null || !hasher.VerifyPassword(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Wrong email or password");

        return new LoginResponse(tokens.GenerateToken(user));
    }

    // el user min el database mish min el token, ashan law inhazaf aw tghayyar byban fawran
    public async Task<UserResponse> Me(Guid id)
    {
        var user = await db.Users.FindAsync(id) ?? throw new UnauthorizedAccessException("Log in again");
        return UserResponse.From(user);
    }

    // awwal system owner min el secrets, w baad ma yinwujad ma bnistaamilhom
    public async Task CreateFirstOwner(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        if (await db.Users.AnyAsync(u => u.Role == Roles.Owner)) return;

        await db.InsertAsync(new User
        {
            Id = Guid.NewGuid(),
            Email = email.Trim().ToLower(),
            Name = "System owner",
            PasswordHash = hasher.HashAndSaltPassword(password),
            Role = Roles.Owner,
            // el owner mish mowazzaf, bas el column bidu tarikh
            FirstDay = clock.Now.Date
        });
    }
}

public record LoginRequest(string Email, string Password);

public record LoginResponse(string Token);

// ma fih password hash bi qasd
public record UserResponse(Guid Id, string Email, string Name, string Role, DateTime FirstDay, DateTime? LastDay)
{
    public static UserResponse From(User u) => new(u.Id, u.Email, u.Name, u.Role, u.FirstDay, u.LastDay);
}

// nafs el kalimat elli bil database
public static class Roles
{
    public const string Employee = "employee";
    public const string Accountant = "accountant";
    public const string Owner = "owner";
}
