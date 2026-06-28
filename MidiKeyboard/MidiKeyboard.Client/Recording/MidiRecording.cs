namespace MidiKeyboard.Client.Recording;

public sealed class MidiRecording
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Untitled Recording";
    public double BPM { get; set; } = 120;
    public int BeatsPerMeasure { get; set; } = 4;
    public int BeatUnit { get; set; } = 4;
    public int PPQ { get; set; } = 480;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public List<MidiRecordedEvent> Events { get; set; } = new();

    public bool HasEvents => Events.Count > 0;

    public double DurationSeconds
    {
        get
        {
            if (Events.Count == 0)
            {
                return 0;
            }

            return Events.Max(midiEvent => midiEvent.TimeInSeconds + Math.Max(0, midiEvent.Duration));
        }
    }

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            Id = Guid.NewGuid().ToString("N");
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            Name = "Untitled Recording";
        }

        BPM = Math.Clamp(BPM, 40, 240);
        BeatsPerMeasure = Math.Clamp(BeatsPerMeasure, 1, 16);
        BeatUnit = Math.Clamp(BeatUnit, 1, 16);
        PPQ = Math.Clamp(PPQ, 24, 9600);
        Events ??= new List<MidiRecordedEvent>();

        foreach (var midiEvent in Events)
        {
            midiEvent.MidiNote = Math.Clamp(midiEvent.MidiNote, 0, 127);
            midiEvent.Velocity = Math.Clamp(midiEvent.Velocity, 0, 127);
            midiEvent.TimeInTicks = Math.Max(0, midiEvent.TimeInTicks);
            midiEvent.TimeInSeconds = Math.Max(0, midiEvent.TimeInSeconds);
            midiEvent.Duration = Math.Max(0, midiEvent.Duration);
        }

        Events = Events
            .OrderBy(midiEvent => midiEvent.TimeInTicks)
            .ThenBy(midiEvent => midiEvent.EventType == MidiRecordedEventType.NoteOff ? 0 : 1)
            .ToList();
    }
}
