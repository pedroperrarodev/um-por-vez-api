using UmPorVez.Domain.Users;

namespace UmPorVez.UnitTests;

public sealed class UserTests
{
    [Fact]
    public void Email_is_trimmed_and_lowercased()
    {
        var user = new User("Pedro", " Pedro@X.com ", "hash", DateTimeOffset.UnixEpoch);

        Assert.Equal("pedro@x.com", user.Email);
    }
}