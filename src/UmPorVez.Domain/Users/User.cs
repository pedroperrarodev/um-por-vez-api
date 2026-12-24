namespace UmPorVez.Domain.Users;

public sealed class User
{
    public User(string name, string email, string passwordHash, DateTimeOffset createdAt)
    {
        Name = name.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string TimeZone { get; private set; } = "America/Sao_Paulo";
    public DateTimeOffset CreatedAt { get; private set; }
}