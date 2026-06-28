using MidiKeyboard.Client.Models;
using NAudio;
using NAudio.Wave;

namespace MidiKeyboard.Client.Audio;

public sealed class AudioEngineHost : IAudioEngine, ISampleProvider
{
    private readonly object syncRoot = new();
    private readonly SynthAudioEngine synthEngine = new();
    private readonly SoundFontAudioEngine soundFontEngine = new();
    private ISampleProvider activeProvider;
    private WaveOutEvent? output;
    private bool disposed;

    public AudioEngineHost()
    {
        activeProvider = synthEngine;
        WaveFormat = synthEngine.WaveFormat;

        try
        {
            output = new WaveOutEvent
            {
                DesiredLatency = 80,
                NumberOfBuffers = 3
            };
            output.Init(this);
            output.Play();
        }
        catch (Exception ex) when (ex is MmException or InvalidOperationException)
        {
            StatusMessage = $"Audio output is unavailable: {ex.Message}";
            output?.Dispose();
            output = null;
        }
    }

    public WaveFormat WaveFormat { get; }
    public string? StatusMessage { get; private set; }

    public void ApplyPreset(InstrumentPreset preset)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        var clone = preset.Clone();
        clone.Normalize();

        lock (syncRoot)
        {
            StatusMessage = null;

            if (clone.Type == InstrumentPresetType.SoundFont)
            {
                if (soundFontEngine.ApplyPreset(clone))
                {
                    activeProvider = soundFontEngine;
                    StatusMessage = $"SoundFont ready. Attack={clone.Attack:0.000}s Release={clone.Release:0.000}s";
                    return;
                }

                var fallback = clone.Clone();
                fallback.Type = InstrumentPresetType.Synth;
                fallback.Waveform = SynthWaveform.Sine;
                synthEngine.ApplyPreset(fallback);
                activeProvider = synthEngine;
                StatusMessage = $"SoundFont unavailable, using synth fallback. {soundFontEngine.LastError}";
                return;
            }

            synthEngine.ApplyPreset(clone);
            activeProvider = synthEngine;
            StatusMessage = $"Synth ready. Attack={clone.Attack:0.000}s Release={clone.Release:0.000}s";
        }
    }

    public void NoteOn(int midiNote, int velocity = 100)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        lock (syncRoot)
        {
            if (activeProvider == soundFontEngine)
            {
                soundFontEngine.NoteOn(midiNote, velocity);
            }
            else
            {
                synthEngine.NoteOn(midiNote, velocity);
            }
        }
    }

    public void NoteOff(int midiNote)
    {
        if (disposed)
        {
            return;
        }

        lock (syncRoot)
        {
            if (activeProvider == soundFontEngine)
            {
                soundFontEngine.NoteOff(midiNote);
            }
            else
            {
                synthEngine.NoteOff(midiNote);
            }
        }
    }

    public void AllNotesOff(bool immediate = false)
    {
        if (disposed)
        {
            return;
        }

        lock (syncRoot)
        {
            synthEngine.AllNotesOff(immediate);
            soundFontEngine.AllNotesOff(immediate);
        }
    }

    public int Read(float[] buffer, int offset, int count)
    {
        ISampleProvider provider;

        lock (syncRoot)
        {
            provider = activeProvider;
        }

        return provider.Read(buffer, offset, count);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        AllNotesOff(true);
        disposed = true;
        output?.Stop();
        output?.Dispose();
    }
}
