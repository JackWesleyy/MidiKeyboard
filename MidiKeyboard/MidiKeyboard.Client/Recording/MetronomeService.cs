using System.Diagnostics;
using NAudio;
using NAudio.Wave;

namespace MidiKeyboard.Client.Recording;

public sealed class MetronomeService : IDisposable
{
    private readonly MetronomeClickProvider clickProvider = new();
    private readonly object syncRoot = new();
    private readonly Stopwatch stopwatch = new();
    private WaveOutEvent? output;
    private System.Threading.Timer? timer;
    private int beatIndex;
    private int? maxBeats;
    private Action? completedCallback;
    private Action<int, int>? beatCallback;
    private bool disposed;

    public MetronomeService()
    {
        try
        {
            output = new WaveOutEvent
            {
                DesiredLatency = 50,
                NumberOfBuffers = 2
            };
            output.Init(clickProvider);
            output.Play();
        }
        catch (Exception ex) when (ex is MmException or InvalidOperationException)
        {
            StatusMessage = $"Metronome audio unavailable: {ex.Message}";
            output?.Dispose();
            output = null;
        }
    }

    public bool IsMetronomeEnabled { get; set; }
    public double BPM { get; private set; } = 120;
    public int BeatsPerMeasure { get; private set; } = 4;
    public double Volume
    {
        get => clickProvider.Volume;
        set => clickProvider.Volume = value;
    }

    public bool IsRunning { get; private set; }
    public string? StatusMessage { get; private set; }

    public void Start(
        double bpm,
        int beatsPerMeasure,
        bool forceAudible = false,
        int? beatLimit = null,
        Action? completed = null,
        Action<int, int>? beatChanged = null)
    {
        if (disposed)
        {
            return;
        }

        Stop();

        lock (syncRoot)
        {
            BPM = Math.Clamp(bpm, 40, 240);
            BeatsPerMeasure = Math.Clamp(beatsPerMeasure, 1, 16);
            maxBeats = beatLimit;
            completedCallback = completed;
            beatCallback = beatChanged;
            beatIndex = 0;
            ForceAudible = forceAudible;
            IsRunning = true;
            stopwatch.Restart();
            timer = new System.Threading.Timer(OnTimer, null, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }
    }

    public void Stop()
    {
        lock (syncRoot)
        {
            IsRunning = false;
            stopwatch.Reset();
            timer?.Dispose();
            timer = null;
            maxBeats = null;
            completedCallback = null;
            beatCallback = null;
        }
    }

    private bool ForceAudible { get; set; }

    private void OnTimer(object? state)
    {
        Action? completed = null;

        lock (syncRoot)
        {
            if (!IsRunning || timer == null)
            {
                return;
            }

            if (maxBeats.HasValue && beatIndex >= maxBeats.Value)
            {
                completed = completedCallback;
                IsRunning = false;
                timer.Dispose();
                timer = null;
                stopwatch.Stop();
            }
            else
            {
                var beatInBar = beatIndex % BeatsPerMeasure;
                if (IsMetronomeEnabled || ForceAudible)
                {
                    clickProvider.Trigger(beatInBar == 0);
                }

                beatCallback?.Invoke(beatIndex / BeatsPerMeasure + 1, beatInBar + 1);
                beatIndex++;
                ScheduleNextBeat();
            }
        }

        completed?.Invoke();
    }

    private void ScheduleNextBeat()
    {
        if (timer == null)
        {
            return;
        }

        var secondsPerBeat = 60.0 / BPM;
        var targetSeconds = beatIndex * secondsPerBeat;
        var dueSeconds = Math.Max(0.001, targetSeconds - stopwatch.Elapsed.TotalSeconds);
        timer.Change(TimeSpan.FromSeconds(dueSeconds), Timeout.InfiniteTimeSpan);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        Stop();
        output?.Stop();
        output?.Dispose();
    }

    private sealed class MetronomeClickProvider : ISampleProvider
    {
        private const int SampleRate = 44100;
        private readonly object syncRoot = new();
        private readonly List<ClickVoice> voices = new();

        public MetronomeClickProvider()
        {
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 2);
        }

        public WaveFormat WaveFormat { get; }
        public double Volume { get; set; } = 0.35;

        public void Trigger(bool accent)
        {
            lock (syncRoot)
            {
                voices.Add(new ClickVoice
                {
                    Frequency = accent ? 1200 : 800,
                    RemainingSamples = (int)(SampleRate * (accent ? 0.075 : 0.055)),
                    TotalSamples = (int)(SampleRate * (accent ? 0.075 : 0.055)),
                    Gain = accent ? 1.0 : 0.65
                });
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            lock (syncRoot)
            {
                for (var i = 0; i < count; i += 2)
                {
                    double sample = 0;

                    for (var voiceIndex = voices.Count - 1; voiceIndex >= 0; voiceIndex--)
                    {
                        var voice = voices[voiceIndex];
                        if (voice.RemainingSamples <= 0)
                        {
                            voices.RemoveAt(voiceIndex);
                            continue;
                        }

                        var age = 1.0 - voice.RemainingSamples / (double)Math.Max(1, voice.TotalSamples);
                        var envelope = Math.Exp(-8.0 * age);
                        sample += Math.Sin(voice.Phase) * envelope * voice.Gain;
                        voice.Phase += 2.0 * Math.PI * voice.Frequency / SampleRate;
                        voice.RemainingSamples--;
                    }

                    var output = (float)Math.Clamp(sample * Volume, -1.0, 1.0);
                    buffer[offset + i] = output;

                    if (i + 1 < count)
                    {
                        buffer[offset + i + 1] = output;
                    }
                }

                return count;
            }
        }

        private sealed class ClickVoice
        {
            public double Frequency { get; init; }
            public int RemainingSamples { get; set; }
            public int TotalSamples { get; init; }
            public double Gain { get; init; }
            public double Phase { get; set; }
        }
    }
}
