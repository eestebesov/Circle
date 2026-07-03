using Circle.Core.Crypto;
using Circle.Core.Enums;
using Circle.Core.Protocol;
using Circle.Core.Services;
using Circle.P2P;

namespace Circle.Core.Tests;

public class DeviceKeyServiceTests
{
    [Fact]
    public void GenerateKeyPair_ReturnsDistinctKeys()
    {
        var (pub, priv) = DeviceKeyService.GenerateKeyPair();
        Assert.NotEqual(pub, priv);
        Assert.NotEmpty(pub);
    }

    [Fact]
    public void SignAndVerify_RoundTrip()
    {
        var (pub, priv) = DeviceKeyService.GenerateKeyPair();
        var data = "circle-test"u8.ToArray();
        var sig = DeviceKeyService.Sign(priv, data);
        Assert.True(DeviceKeyService.Verify(pub, data, sig));
    }

    [Fact]
    public void EncryptDecrypt_RoundTrip()
    {
        var key = DeviceKeyService.GenerateGroupKey();
        var plain = "secret payload"u8.ToArray();
        var enc = DeviceKeyService.EncryptGroupPayload(key, plain);
        var dec = DeviceKeyService.DecryptGroupPayload(key, enc);
        Assert.Equal(plain, dec);
    }
}

public class RolePermissionsTests
{
    [Theory]
    [InlineData(MemberRole.Admin, false, true)]
    [InlineData(MemberRole.Adult, false, false)]
    [InlineData(MemberRole.Adult, true, true)]
    [InlineData(MemberRole.Child, true, false)]
    public void CanManageFinances(MemberRole role, bool visibleToAdults, bool expected)
        => Assert.Equal(expected, RolePermissions.CanManageFinances(role, visibleToAdults));

    [Fact]
    public void VectorClock_IncrementsAndMerges()
    {
        var clock = new VectorClockState();
        var a = clock.Next();
        var b = clock.Next();
        Assert.True(b > a);
        clock.Merge(100);
        Assert.Equal(100, clock.Next() - 1);
    }
}
