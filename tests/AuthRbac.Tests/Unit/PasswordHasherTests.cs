using AuthRbac.Api.Services;
using Xunit;

namespace AuthRbac.Tests.Unit;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_Then_Verify_Succeeds()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash("Sup3rSecret!");

        Assert.True(hasher.Verify("Sup3rSecret!", hash));
    }

    [Fact]
    public void Verify_WithWrongPassword_Fails()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash("Sup3rSecret!");

        Assert.False(hasher.Verify("WrongPassword", hash));
    }
}
