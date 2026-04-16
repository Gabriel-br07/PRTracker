using FluentAssertions;
using PRTracker.Application.UseCases.Identity;

namespace PRTracker.UnitTests.Unit;

public sealed class RefreshTokenCryptoTests
{
    [Fact]
    public void Should_verify_roundtrip_when_token_and_pepper_match()
    {
        var token = RefreshTokenCrypto.GenerateToken();
        const string pepper = "test-pepper";

        var hash = RefreshTokenCrypto.HashToken(token, pepper);

        RefreshTokenCrypto.Verify(token, pepper, hash).Should().BeTrue();
        RefreshTokenCrypto.Verify(token + "x", pepper, hash).Should().BeFalse();
        RefreshTokenCrypto.Verify(token, pepper + "x", hash).Should().BeFalse();
    }
}
