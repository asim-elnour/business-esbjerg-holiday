using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace Service;

// el app bishuf el interface bas, fa mumkin nghayyer el algorithm baadein
public interface IPasswordHasher
{
    string HashAndSaltPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);
}

public class Argon2PasswordHasher : IPasswordHasher
{
    // salt jdid lakol password, ashan nafs el password ma yaati nafs el hash
    public string HashAndSaltPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        return HashPassword(password, Convert.ToBase64String(salt));
    }

    // el login: bnhash el password elli katabo bnafs el salt w bnqaren
    public bool VerifyPassword(string password, string hashedPassword)
    {
        var parts = hashedPassword.Split('.');
        if (parts.Length != 2) return false;

        var computed = HashPassword(password, parts[1]);

        // el muqarane btakhod nafs el waqt, ashan el waqt ma yfdah shi
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(computed), Encoding.UTF8.GetBytes(hashedPassword));
    }

    // Argon2id biakhod waqt w memory bi qasd, ashan el takhmin yghla ala el hacker
    private static string HashPassword(string password, string salt)
    {
        var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = Convert.FromBase64String(salt),
            MemorySize = 64 * 1024,
            Iterations = 3,
            DegreeOfParallelism = 4
        };

        // el hash wel salt bnafs el column: "hash.salt"
        var hash = Convert.ToBase64String(argon2.GetBytes(32));
        return $"{hash}.{salt}";
    }
}
