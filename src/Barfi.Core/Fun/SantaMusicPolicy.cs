namespace Barfi.Core.Fun;

/// <summary>
/// Rules for Santa's audio when he arrives, so a song already playing on the
/// vinyl/gramophone player is never stopped, paused, ducked or faded.
/// </summary>
public static class SantaMusicPolicy
{
    /// <summary>
    /// When the gramophone is playing (or starting) a song, Santa must not start
    /// his own song or the ho-ho-ho/jingle. He still flies; the player keeps going
    /// at normal volume until the user stops it or the song ends. When the player
    /// is idle, Santa's song and jingle follow the user's settings as before.
    /// Starting the player while Santa is already singing is a separate path
    /// (the player is allowed to take over).
    /// </summary>
    public static bool PlaySantaSong(bool playerPlaying, bool santaMusicEnabled)
        => santaMusicEnabled && !playerPlaying;

    public static bool PlayJingle(bool playerPlaying, bool santaJingleEnabled)
        => santaJingleEnabled && !playerPlaying;
}
