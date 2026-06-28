namespace MidiKeyboard.Client.Models;

public sealed class KeyMapping
{
    public string Key { get; set; } = string.Empty;
    public int MidiNote { get; set; } = 60;

    public KeyMapping()
    {
    }

    public KeyMapping(string key, int midiNote)
    {
        Key = key;
        MidiNote = midiNote;
    }
}

public sealed class KeyMap
{
    public List<KeyMapping> Mappings { get; set; } = new();

    public static KeyMap CreateDefault()
    {
        return new KeyMap
        {
            Mappings =
            {
                new("Z", 60),
                new("S", 61),
                new("X", 62),
                new("D", 63),
                new("C", 64),
                new("V", 65),
                new("G", 66),
                new("B", 67),
                new("H", 68),
                new("N", 69),
                new("J", 70),
                new("M", 71),
                new("Q", 72),
                new("2", 73),
                new("W", 74),
                new("3", 75),
                new("E", 76),
                new("R", 77),
                new("5", 78),
                new("T", 79),
                new("6", 80),
                new("Y", 81),
                new("7", 82),
                new("U", 83),
                new("I", 84),
                new("9", 85),
                new("O", 86),
                new("0", 87),
                new("P", 88),
                new("[", 89),
                new("-", 90),
                new("]", 91),
                new("=", 92),
                new("\\", 93),
                new("BACKSPACE", 94),
                new("ENTER", 95)
            }
        };
    }

    public static KeyMap CreateLegacy()
    {
        return new KeyMap
        {
            Mappings =
            {
                new("A", 60),
                new("W", 61),
                new("S", 62),
                new("E", 63),
                new("D", 64),
                new("F", 65),
                new("T", 66),
                new("G", 67),
                new("Y", 68),
                new("H", 69),
                new("U", 70),
                new("J", 71)
            }
        };
    }

    public KeyMap Clone()
    {
        return new KeyMap
        {
            Mappings = Mappings.Select(mapping => new KeyMapping(mapping.Key, mapping.MidiNote)).ToList()
        };
    }

    public void Normalize()
    {
        Mappings ??= new List<KeyMapping>();

        foreach (var mapping in Mappings)
        {
            mapping.Key = (mapping.Key ?? string.Empty).Trim().ToUpperInvariant();
            mapping.MidiNote = Math.Clamp(mapping.MidiNote, 0, 127);
        }

        Mappings = Mappings
            .Where(mapping => !string.IsNullOrWhiteSpace(mapping.Key))
            .GroupBy(mapping => mapping.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }
}
