using Barfi.Core.Fun;

namespace Barfi.Tests;

public class SantaMusicPolicyTests
{
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void SantaSongDoesNotStartWhilePlayerIsPlaying(bool playerPlaying, bool santaMusicEnabled, bool expected)
        => Assert.Equal(expected, SantaMusicPolicy.PlaySantaSong(playerPlaying, santaMusicEnabled));

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void JingleDoesNotPlayWhilePlayerIsPlaying(bool playerPlaying, bool santaJingleEnabled, bool expected)
        => Assert.Equal(expected, SantaMusicPolicy.PlayJingle(playerPlaying, santaJingleEnabled));

    [Fact]
    public void PlayerKeepsPriorityOnScheduledOrManualArrival()
    {
        // Same rule for an automatic visit and for "Call Santa".
        Assert.False(SantaMusicPolicy.PlaySantaSong(playerPlaying: true, santaMusicEnabled: true));
        Assert.False(SantaMusicPolicy.PlayJingle(playerPlaying: true, santaJingleEnabled: true));
        Assert.True(SantaMusicPolicy.PlaySantaSong(playerPlaying: false, santaMusicEnabled: true));
        Assert.True(SantaMusicPolicy.PlayJingle(playerPlaying: false, santaJingleEnabled: true));
    }
}
