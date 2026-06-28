using System.Diagnostics;
using MeltySynth;
using MidiKeyboard.Client.Models;
using NAudio.Wave;

namespace MidiKeyboard.Client.Audio;

public sealed class SoundFontAudioEngine : ISampleProvider
{
    private const int SampleRate = 44100;
    private readonly object syncRoot = new();
    private readonly List<SoundFontVoice> voices = new();
    private SoundFont? soundFont;
    private InstrumentPreset currentPreset = new()
    {
        Type = InstrumentPresetType.SoundFont
    };
    private float[] mixLeftBuffer = Array.Empty<float>();
    private float[] mixRightBuffer = Array.Empty<float>();
    private float[] voiceLeftBuffer = Array.Empty<float>();
    private float[] voiceRightBuffer = Array.Empty<float>();
    private string loadedPath = string.Empty;
    private bool effectsEnabled;
    private float outputGain = 0.35f;

    public SoundFontAudioEngine()
    {
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 2);
    }

    public WaveFormat WaveFormat { get; }
    public string? LastError { get; private set; }

    public bool ApplyPreset(InstrumentPreset preset)
    {
        var clone = preset.Clone();
        clone.Normalize();
        LastError = null;

        if (string.IsNullOrWhiteSpace(clone.SoundFontPath) || !File.Exists(clone.SoundFontPath))
        {
            LastError = "SoundFont file is missing.";
            return false;
        }

        lock (syncRoot)
        {
            try
            {
                if (soundFont == null || !loadedPath.Equals(clone.SoundFontPath, StringComparison.OrdinalIgnoreCase))
                {
                    soundFont = new SoundFont(clone.SoundFontPath);
                    loadedPath = clone.SoundFontPath;
                    voices.Clear();
                }

                currentPreset = clone;
                effectsEnabled = clone.ReverbAmount > 0.001 || clone.ChorusAmount > 0.001;
                outputGain = (float)clone.Volume;

                Debug.WriteLine($"SoundFont preset applied: Attack={clone.Attack:0.000}s Release={clone.Release:0.000}s Program={clone.Program}");
                return true;
            }
            catch (Exception ex)
            {
                soundFont = null;
                loadedPath = string.Empty;
                voices.Clear();
                LastError = ex.Message;
                return false;
            }
        }
    }

    public void NoteOn(int midiNote, int velocity = 100)
    {
        lock (syncRoot)
        {
            if (soundFont == null)
            {
                return;
            }

            midiNote = Math.Clamp(midiNote, 0, 127);
            velocity = Math.Clamp(velocity, 1, 127);

            var voice = new SoundFontVoice(soundFont, currentPreset, effectsEnabled, midiNote, velocity);
            voices.Add(voice);
        }
    }

    public void NoteOff(int midiNote)
    {
        lock (syncRoot)
        {
            midiNote = Math.Clamp(midiNote, 0, 127);

            foreach (var voice in voices.Where(voice => voice.MidiNote == midiNote && !voice.IsReleasing))
            {
                voice.NoteOff(currentPreset.Release);
            }
        }
    }

    public void AllNotesOff(bool immediate = false)
    {
        lock (syncRoot)
        {
            if (immediate)
            {
                foreach (var voice in voices)
                {
                    voice.StopImmediately();
                }

                voices.Clear();
                return;
            }

            foreach (var voice in voices.Where(voice => !voice.IsReleasing))
            {
                voice.NoteOff(currentPreset.Release);
            }
        }
    }

    public int Read(float[] buffer, int offset, int count)
    {
        lock (syncRoot)
        {
            var frames = count / 2;
            EnsureRenderBuffers(frames);
            Array.Clear(mixLeftBuffer, 0, frames);
            Array.Clear(mixRightBuffer, 0, frames);

            for (var voiceIndex = voices.Count - 1; voiceIndex >= 0; voiceIndex--)
            {
                var voice = voices[voiceIndex];
                Array.Clear(voiceLeftBuffer, 0, frames);
                Array.Clear(voiceRightBuffer, 0, frames);

                voice.Render(voiceLeftBuffer.AsSpan(0, frames), voiceRightBuffer.AsSpan(0, frames));

                for (var frame = 0; frame < frames; frame++)
                {
                    var gain = voice.NextEnvelopeGain();
                    mixLeftBuffer[frame] += voiceLeftBuffer[frame] * gain;
                    mixRightBuffer[frame] += voiceRightBuffer[frame] * gain;
                }

                if (voice.IsFinished)
                {
                    voice.StopImmediately();
                    voices.RemoveAt(voiceIndex);
                }
            }

            var polyphonyGain = voices.Count > 1 ? 1.0f / (float)Math.Sqrt(voices.Count) : 1.0f;
            for (var frame = 0; frame < frames; frame++)
            {
                buffer[offset + frame * 2] = Math.Clamp(mixLeftBuffer[frame] * outputGain * polyphonyGain, -1f, 1f);
                buffer[offset + frame * 2 + 1] = Math.Clamp(mixRightBuffer[frame] * outputGain * polyphonyGain, -1f, 1f);
            }

            if (count % 2 != 0)
            {
                buffer[offset + count - 1] = 0;
            }

            return count;
        }
    }

    private void EnsureRenderBuffers(int frames)
    {
        if (mixLeftBuffer.Length >= frames)
        {
            return;
        }

        mixLeftBuffer = new float[frames];
        mixRightBuffer = new float[frames];
        voiceLeftBuffer = new float[frames];
        voiceRightBuffer = new float[frames];
    }

    private sealed class SoundFontVoice
    {
        private readonly Synthesizer synthesizer;
        private readonly AdsrEnvelope envelope;

        public SoundFontVoice(SoundFont soundFont, InstrumentPreset preset, bool effectsEnabled, int midiNote, int velocity)
        {
            MidiNote = midiNote;
            synthesizer = new Synthesizer(soundFont, new SynthesizerSettings(SampleRate)
            {
                MaximumPolyphony = 8,
                EnableReverbAndChorus = effectsEnabled
            });
            envelope = new AdsrEnvelope(preset.Attack, 0, 1, preset.Release);

            synthesizer.MasterVolume = 1.0F;
            synthesizer.ProcessMidiMessage(0, 0xB0, 0, preset.Bank);
            synthesizer.ProcessMidiMessage(0, 0xB0, 32, 0);
            synthesizer.ProcessMidiMessage(0, 0xB0, 91, (int)Math.Round(preset.ReverbAmount * 127));
            synthesizer.ProcessMidiMessage(0, 0xB0, 93, (int)Math.Round(preset.ChorusAmount * 127));
            synthesizer.ProcessMidiMessage(0, 0xC0, preset.Program, 0);
            synthesizer.NoteOn(0, midiNote, velocity);
        }

        public int MidiNote { get; }
        public bool IsReleasing { get; private set; }
        public bool IsFinished => envelope.IsOff;

        public void NoteOff(double releaseSeconds)
        {
            if (IsReleasing)
            {
                return;
            }

            IsReleasing = true;
            envelope.NoteOff(releaseSeconds);
        }

        public void Render(Span<float> left, Span<float> right)
        {
            synthesizer.Render(left, right);
        }

        public float NextEnvelopeGain()
        {
            return envelope.Next(SampleRate);
        }

        public void StopImmediately()
        {
            synthesizer.NoteOffAll(0, true);
        }
    }
}
