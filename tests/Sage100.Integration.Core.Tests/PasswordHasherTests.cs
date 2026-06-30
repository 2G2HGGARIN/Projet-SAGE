using Sage100.Integration.Data.Security;
using Xunit;

namespace Sage100.Integration.Core.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_AcceptsCorrectPassword()
    {
        var (hash, salt) = PasswordHasher.Hash("S3cret!2026");
        Assert.True(PasswordHasher.Verify("S3cret!2026", hash, salt));
    }

    [Fact]
    public void Verify_RejectsWrongPassword()
    {
        var (hash, salt) = PasswordHasher.Hash("S3cret!2026");
        Assert.False(PasswordHasher.Verify("mauvais", hash, salt));
    }

    [Fact]
    public void Hash_UsesRandomSalt_DifferentHashesForSamePassword()
    {
        var (hash1, salt1) = PasswordHasher.Hash("identique");
        var (hash2, salt2) = PasswordHasher.Hash("identique");
        Assert.NotEqual(salt1, salt2);
        Assert.NotEqual(hash1, hash2);
    }
}
