namespace UmPorVez.Domain.Users;

public sealed class Session
{
    public Session(Guid userId, string refreshTokenHash, string? device, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        UserId = userId;
        RefreshTokenHash = refreshTokenHash;
        Device = device;
        CreatedAt = createdAt;
        LastUsedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public string RefreshTokenHash { get; private set; }
    public string? PreviousTokenHash { get; private set; }
    public string? Device { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastUsedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
}