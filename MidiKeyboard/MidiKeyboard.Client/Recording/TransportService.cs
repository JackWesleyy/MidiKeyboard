using System.Diagnostics;

namespace MidiKeyboard.Client.Recording;

public enum TransportState
{
    Stopped,
    Playing,
    Recording,
    CountIn
}

public sealed class TransportService
{
    private readonly Stopwatch stopwatch = new();

    public double BPM { get; set; } = 120;
    public int BeatsPerMeasure { get; set; } = 4;
    public int BeatUnit { get; set; } = 4;
    public int PPQ { get; set; } = 480;
    public bool IsMetronomeEnabled { get; set; }
    public int CurrentTick => SecondsToTicks(CurrentSeconds);
    public int CurrentBeat => GetBarBeat(CurrentTick).Beat;
    public DateTimeOffset? RecordingStartTime { get; private set; }
    public TransportState State { get; private set; } = TransportState.Stopped;
    public bool IsPlaying => State == TransportState.Playing;
    public bool IsRecording => State == TransportState.Recording;
    public bool IsCountIn => State == TransportState.CountIn;
    public double CurrentSeconds => stopwatch.IsRunning ? stopwatch.Elapsed.TotalSeconds : 0;

    public void ApplySettings(double bpm, int beatsPerMeasure, int beatUnit = 4, int ppq = 480, bool metronomeEnabled = false)
    {
        BPM = Math.Clamp(bpm, 40, 240);
        BeatsPerMeasure = Math.Clamp(beatsPerMeasure, 1, 16);
        BeatUnit = Math.Clamp(beatUnit, 1, 16);
        PPQ = Math.Clamp(ppq, 24, 9600);
        IsMetronomeEnabled = metronomeEnabled;
    }

    public void StartPlaying()
    {
        RecordingStartTime = null;
        Restart(TransportState.Playing);
    }

    public void StartCountIn()
    {
        RecordingStartTime = null;
        Restart(TransportState.CountIn);
    }

    public void StartRecording()
    {
        RecordingStartTime = DateTimeOffset.Now;
        Restart(TransportState.Recording);
    }

    public void Stop()
    {
        stopwatch.Reset();
        RecordingStartTime = null;
        State = TransportState.Stopped;
    }

    public double SecondsPerBeat => 60.0 / BPM;
    public double SecondsPerMeasure => BeatsPerMeasure * SecondsPerBeat;

    public int SecondsToTicks(double seconds)
    {
        return (int)Math.Round(Math.Max(0, seconds) * BPM * PPQ / 60.0);
    }

    public double TicksToSeconds(long ticks)
    {
        return Math.Max(0, ticks) * 60.0 / (BPM * PPQ);
    }

    public (int Bar, int Beat) GetBarBeat(long tick)
    {
        var ticksPerMeasure = Math.Max(1, BeatsPerMeasure * PPQ);
        var bar = (int)(tick / ticksPerMeasure) + 1;
        var beat = (int)((tick % ticksPerMeasure) / PPQ) + 1;
        return (bar, Math.Clamp(beat, 1, BeatsPerMeasure));
    }

    private void Restart(TransportState state)
    {
        stopwatch.Restart();
        State = state;
    }
}
