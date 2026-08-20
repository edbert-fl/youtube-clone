using FluentAssertions;
using YouTubeClone.Infrastructure.Security;

namespace YouTubeClone.UnitTests;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ThenVerify_SucceedsForSamePassword()
    {
        var hash = _hasher.Hash("correct-horse");

        _hasher.Verify(hash, "correct-horse").Should().BeTrue();
        _hasher.Verify(hash, "wrong-password").Should().BeFalse();
    }

    [Fact]
    public void Hash_ProducesDifferentSalts()
    {
        var first = _hasher.Hash("same-password");
        var second = _hasher.Hash("same-password");

        first.Should().NotBe(second);
    }
}
