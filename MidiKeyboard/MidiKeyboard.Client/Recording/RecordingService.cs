using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MidiKeyboard.Client.Recording;

public sealed class RecordingService
{
    private readonly Stopwatch stopwatch = new();
    private readonly Dictionary<int, Stack<MidiRecordedEvent>> activeNoteOns = new();
    private readonly JsonSerializerOptions jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
    private MidiRecording recording = CreateEmptyRecording();

    public bool IsRecording { get; private set; }
    public double ElapsedSeconds => stopwatch.IsRunning ? stopwatch.Elapsed.TotalSeconds : 0;

    public void StartRecording(double bpm, int beatsPerMeasure, int beatUnit, int ppq, string? name = null)
    {
        recording = new MidiRecording
        {
            Name = string.IsNullOrWhiteSpace(name) ? $"Recording {DateTime.Now:yyyy-MM-dd HH-mm-ss}" : name,
            BPM = Math.Clamp(bpm, 40, 240),
            BeatsPerMeasure = Math.Clamp(beatsPerMeasure, 1, 16),
            BeatUnit = Math.Clamp(beatUnit, 1, 16),
            PPQ = Math.Clamp(ppq, 24, 9600),
            CreatedAt = DateTimeOffset.Now
        };
        activeNoteOns.Clear();
        IsRecording = true;
        stopwatch.Restart();
    }

    public MidiRecording StopRecording()
    {
        if (!IsRecording)
        {
            return GetRecording();
        }

        foreach (var note in activeNoteOns.Keys.ToList())
        {
            AddNoteOff(note);
        }

        activeNoteOns.Clear();
        stopwatch.Stop();
        IsRecording = false;
        recording.Normalize();
        return GetRecording();
    }

    public void ClearRecording()
    {
        activeNoteOns.Clear();
        stopwatch.Reset();
        IsRecording = false;
        recording = CreateEmptyRecording();
    }

    public void AddNoteOn(int midiNote, int velocity)
    {
        if (!IsRecording)
        {
            return;
        }

        var midiEvent = CreateEvent(MidiRecordedEventType.NoteOn, midiNote, velocity);
        recording.Events.Add(midiEvent);

        if (!activeNoteOns.TryGetValue(midiNote, out var stack))
        {
            stack = new Stack<MidiRecordedEvent>();
            activeNoteOns[midiNote] = stack;
        }

        stack.Push(midiEvent);
    }

    public void AddNoteOff(int midiNote)
    {
        if (!IsRecording)
        {
            return;
        }

        var midiEvent = CreateEvent(MidiRecordedEventType.NoteOff, midiNote, 0);
        recording.Events.Add(midiEvent);

        if (activeNoteOns.TryGetValue(midiNote, out var stack) && stack.Count > 0)
        {
            var noteOn = stack.Pop();
            noteOn.Duration = Math.Max(0, midiEvent.TimeInSeconds - noteOn.TimeInSeconds);

            if (stack.Count == 0)
            {
                activeNoteOns.Remove(midiNote);
            }
        }
    }

    public MidiRecording GetRecording()
    {
        recording.Normalize();
        return recording;
    }

    public void SetRecording(MidiRecording newRecording)
    {
        newRecording.Normalize();
        activeNoteOns.Clear();
        stopwatch.Reset();
        IsRecording = false;
        recording = newRecording;
    }

    public void SaveRecording(string path)
    {
        var json = JsonSerializer.Serialize(GetRecording(), jsonOptions);
        File.WriteAllText(path, json);
    }

    public MidiRecording LoadRecording(string path)
    {
        var json = File.ReadAllText(path);
        var loaded = JsonSerializer.Deserialize<MidiRecording>(json, jsonOptions)
            ?? throw new JsonException("Recording JSON is empty.");
        loaded.Normalize();
        SetRecording(loaded);
        return loaded;
    }

    private MidiRecordedEvent CreateEvent(MidiRecordedEventType eventType, int midiNote, int velocity)
    {
        var seconds = stopwatch.Elapsed.TotalSeconds;

        return new MidiRecordedEvent
        {
            EventType = eventType,
            MidiNote = Math.Clamp(midiNote, 0, 127),
            Velocity = Math.Clamp(velocity, 0, 127),
            TimeInTicks = SecondsToTicks(seconds),
            TimeInSeconds = seconds
        };
    }

    private long SecondsToTicks(double seconds)
    {
        return (long)Math.Round(seconds * recording.BPM * recording.PPQ / 60.0);
    }

    private static MidiRecording CreateEmptyRecording()
    {
        return new MidiRecording
        {
            Name = "Untitled Recording",
            BPM = 120,
            BeatsPerMeasure = 4,
            BeatUnit = 4,
            PPQ = 480
        };
    }
}
