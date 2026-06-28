namespace MidiKeyboard.Client.Recording;

public enum MidiRecordedEventType
{
    NoteOn,
    NoteOff
}

public sealed class MidiRecordedEvent
{
    public MidiRecordedEventType EventType { get; set; }
    public int MidiNote { get; set; }
    public int Velocity { get; set; }
    public long TimeInTicks { get; set; }
    public double TimeInSeconds { get; set; }
    public double Duration { get; set; }
}
