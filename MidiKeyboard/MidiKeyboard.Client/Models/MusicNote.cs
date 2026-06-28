namespace MidiKeyboard.Client.Models;

public static class MusicNote
{
    private static readonly string[] Names =
    {
        "C",
        "C#",
        "D",
        "D#",
        "E",
        "F",
        "F#",
        "G",
        "G#",
        "A",
        "A#",
        "B"
    };

    public static string GetName(int midiNote)
    {
        midiNote = Math.Clamp(midiNote, 0, 127);
        var octave = midiNote / 12 - 1;
        return $"{Names[midiNote % 12]}{octave}";
    }

    public static bool IsBlackKey(int midiNote)
    {
        var semitone = ((midiNote % 12) + 12) % 12;
        return semitone is 1 or 3 or 6 or 8 or 10;
    }
}
