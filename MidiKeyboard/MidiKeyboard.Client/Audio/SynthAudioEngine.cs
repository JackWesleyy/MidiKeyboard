using MidiKeyboard.Client.Models;
using NAudio.Wave;
using System.Diagnostics;

namespace MidiKeyboard.Client.Audio;

public sealed class SynthAudioEngine : ISampleProvider
{
    private const int SampleRate = 44100;
    private readonly object syncRoot = new();
    private readonly Dictionary<int, Voice> voices = new();
    private readonly float[] reverbLeft = new float[(int)(SampleRate * 0.37)];
    private readonly float[] reverbRight = new float[(int)(SampleRate * 0.43)];
    private readonly float[] chorusLeft = new float[(int)(SampleRate * 0.05)];
    private readonly float[] chorusRight = new float[(int)(SampleRate * 0.05)];
    private InstrumentPreset currentPreset = new();
    private int reverbLeftIndex;
    private int reverbRightIndex;
    private int chorusIndex;
    private double chorusPhase;

    public SynthAudioEngine()
    {
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 2);
    }

    public WaveFormat WaveFormat { get; }

    public void ApplyPreset(InstrumentPreset preset)
    {
        var clone = preset.Clone();
        clone.Normalize();

        lock (syncRoot)
        {
            currentPreset = clone;
        }

        Debug.WriteLine($"Synth preset applied: Attack={clone.Attack:0.000}s Release={clone.Release:0.000}s");
    }

    public void NoteOn(int midiNote, int velocity = 100)
    {
        midiNote = Math.Clamp(midiNote, 0, 127);

        lock (syncRoot)
        {
            voices[midiNote] = new Voice(midiNote, currentPreset, SampleRate);
        }
    }

    public void NoteOff(int midiNote)
    {
        lock (syncRoot)
        {
            if (voices.TryGetValue(midiNote, out var voice))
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
                voices.Clear();
                return;
            }

            foreach (var voice in voices.Values)
            {
                voice.NoteOff();
            }
        }
    }

    public int Read(float[] buffer, int offset, int count)
    {
        lock (syncRoot)
        {
            var frames = count / 2;
            var removeList = new List<int>();

            for (var frame = 0; frame < frames; frame++)
            {
                float sample = 0;

                foreach (var voice in voices.Values)
                {
                    sample += voice.NextSample(SampleRate);

                    if (voice.IsFinished)
                    {
                        removeList.Add(voice.MidiNote);
                    }
                }

                foreach (var midiNote in removeList)
                {
                    voices.Remove(midiNote);
                }

                removeList.Clear();

                if (voices.Count > 1)
                {
                    sample /= (float)Math.Sqrt(voices.Count);
                }

                sample *= (float)currentPreset.Volume;
                var output = ApplyEffects(sample, currentPreset.ChorusAmount, currentPreset.ReverbAmount);

                buffer[offset + frame * 2] = Clip(output.Left);
                buffer[offset + frame * 2 + 1] = Clip(output.Right);
            }

            if (count % 2 != 0)
            {
                buffer[offset + count - 1] = 0;
            }

            return count;
        }
    }

    private (float Left, float Right) ApplyEffects(float input, double chorusAmount, double reverbAmount)
    {
        chorusAmount = Math.Clamp(chorusAmount, 0, 1);
        reverbAmount = Math.Clamp(reverbAmount, 0, 1);

        var left = input;
        var right = input;

        if (chorusAmount > 0)
        {
            var modulationLeft = 0.017 + Math.Sin(chorusPhase) * 0.006;
            var modulationRight = 0.021 + Math.Sin(chorusPhase + Math.PI * 0.75) * 0.006;
            var delayedLeft = ReadDelay(chorusLeft, chorusIndex, (int)(modulationLeft * SampleRate));
            var delayedRight = ReadDelay(chorusRight, chorusIndex, (int)(modulationRight * SampleRate));

            chorusLeft[chorusIndex] = input;
            chorusRight[chorusIndex] = input;
            chorusIndex = (chorusIndex + 1) % chorusLeft.Length;
            chorusPhase += 2.0 * Math.PI * 0.33 / SampleRate;
            if (chorusPhase >= Math.PI * 2)
            {
                chorusPhase -= Math.PI * 2;
            }

            left = (float)(left * (1.0 - chorusAmount * 0.25) + delayedLeft * chorusAmount * 0.45);
            right = (float)(right * (1.0 - chorusAmount * 0.25) + delayedRight * chorusAmount * 0.45);
        }

        if (reverbAmount > 0)
        {
            var wetLeft = reverbLeft[reverbLeftIndex];
            var wetRight = reverbRight[reverbRightIndex];

            reverbLeft[reverbLeftIndex] = (float)(left + wetRight * 0.42);
            reverbRight[reverbRightIndex] = (float)(right + wetLeft * 0.38);
            reverbLeftIndex = (reverbLeftIndex + 1) % reverbLeft.Length;
            reverbRightIndex = (reverbRightIndex + 1) % reverbRight.Length;

            left = (float)(left * (1.0 - reverbAmount * 0.35) + wetLeft * reverbAmount * 0.5);
            right = (float)(right * (1.0 - reverbAmount * 0.35) + wetRight * reverbAmount * 0.5);
        }

        return (left, right);
    }

    private static float ReadDelay(float[] buffer, int writeIndex, int delaySamples)
    {
        delaySamples = Math.Clamp(delaySamples, 1, buffer.Length - 1);
        var readIndex = writeIndex - delaySamples;
        if (readIndex < 0)
        {
            readIndex += buffer.Length;
        }

        return buffer[readIndex];
    }

    private static float Clip(float value)
    {
        return Math.Clamp(value, -1f, 1f);
    }
}
