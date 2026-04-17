using FluentAssertions;
using PRTracker.Application.UseCases.Identity;

namespace PRTracker.UnitTests.Unit;

public sealed class SessionFingerprintTests
{
    [Fact]
    public void MatchesCookieToClaim_when_cookie_matches_issued_hash()
    {
        var (plain, hash) = SessionFingerprint.Generate();

        SessionFingerprint.MatchesCookieToClaim(plain, hash).Should().BeTrue();
    }

    [Fact]
    public void MatchesCookieToClaim_fails_when_cookie_tampered()
    {
        var (plain, hash) = SessionFingerprint.Generate();
        var tampered = plain.Length > 0 ? plain[..^1] + (plain[^1] == 'a' ? 'b' : 'a') : plain;

        SessionFingerprint.MatchesCookieToClaim(tampered, hash).Should().BeFalse();
    }

    [Fact]
    public void MatchesCookieToClaim_fails_when_claim_missing()
    {
        var (plain, _) = SessionFingerprint.Generate();

        SessionFingerprint.MatchesCookieToClaim(plain, null).Should().BeFalse();
    }
}
