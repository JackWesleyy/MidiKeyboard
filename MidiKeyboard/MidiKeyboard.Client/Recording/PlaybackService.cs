using System.Diagnostics;

namespace MidiKeyboard.Client.Recording;

public sealed class PlaybackService
{
    private readonly object syncRoot = new();
    private readonly HashSet<int> activeNotes = new();
    private CancellationTokenSource? cancellationTokenSource;
    private Task? playbackTask;
    private Stopwatch stopwatch = new();

    public bool IsPlaying { get; private set; }
    public double CurrentSeconds => stopwatch.IsRunning ? stopwatch.Elapsed.TotalSeconds : 0;
    public Action<int, int>? NoteOn { get; set; }
    public Action<int>? NoteOff { get; set; }
    public Action? Completed { get; set; }

    public void PlayRecording(MidiRecording recording, double bpm, int ppq)
    {
        StopPlayback();

        var events = recording.Events
            .OrderBy(midiEvent => midiEvent.TimeInTicks)
            .ThenBy(midiEvent => midiEvent.EventType == MidiRecordedEventType.NoteOff ? 0 : 1)
            .Select(midiEvent => new ScheduledEvent(
                midiEvent.EventType,
                midiEvent.MidiNote,
                midiEvent.Velocity,
                TicksToSeconds(midiEvent.TimeInTicks, bpm, ppq)))
            .ToList();

        cancellationTokenSource = new CancellationTokenSource();
        var token = cancellationTokenSource.Token;
        IsPlaying = true;
        stopwatch = Stopwatch.StartNew();

        playbackTask = Task.Run(async () =>
        {
            try
            {
                foreach (var midiEvent in events)
                {
                    var delay = midiEvent.TimeInSeconds - stopwatch.Elapsed.TotalSeconds;
                    if (delay > 0)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(delay), token).ConfigureAwait(false);
                    }

                    token.ThrowIfCancellationRequested();

                    if (midiEvent.EventType == MidiRecordedEventType.NoteOn)
                    {
                        lock (syncRoot)
                        {
                            activeNotes.Add(midiEvent.MidiNote);
                        }

                        NoteOn?.Invoke(midiEvent.MidiNote, Math.Clamp(midiEvent.Velocity, 1, 127));
                    }
                    else
                    {
                        lock (syncRoot)
                        {
                            activeNotes.Remove(midiEvent.MidiNote);
                        }

                        NoteOff?.Invoke(midiEvent.MidiNote);
                    }
                }

                ReleaseActiveNotes();
                IsPlaying = false;
                stopwatch.Stop();
                Completed?.Invoke();
            }
            catch (OperationCanceledException)
            {
            }
            catch
            {
                ReleaseActiveNotes();
                IsPlaying = false;
                stopwatch.Stop();
                Completed?.Invoke();
            }
        }, token);
    }

    public void PausePlayback()
    {
        // Reserved for future transport work.
    }

    public void StopPlayback()
    {
        cancellationTokenSource?.Cancel();
        cancellationTokenSource?.Dispose();
        cancellationTokenSource = null;
        ReleaseActiveNotes();
        IsPlaying = false;
        stopwatch.Reset();
    }

    private void ReleaseActiveNotes()
    {
        int[] notes;
        lock (syncRoot)
        {
            notes = activeNotes.ToArray();
            activeNotes.Clear();
        }

        foreach (var note in notes)
        {
            NoteOff?.Invoke(note);
        }
    }

    private static double TicksToSeconds(long ticks, double bpm, int ppq)
    {
        bpm = Math.Clamp(bpm, 40, 240);
        ppq = Math.Clamp(ppq, 24, 9600);
        return Math.Max(0, ticks) * 60.0 / (bpm * ppq);
    }

    private readonly record struct ScheduledEvent(
        MidiRecordedEventType EventType,
        int MidiNote,
        int Velocity,
        double TimeInSeconds);
}
