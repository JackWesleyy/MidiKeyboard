using MidiKeyboard.Client.Models;

namespace MidiKeyboard.Client.Audio;

internal sealed class Voice
{
    private readonly SynthWaveform waveform;
    private readonly AdsrEnvelope envelope;
    private readonly double frequency;
    private readonly double b0;
    private readonly double b1;
    private readonly double b2;
    private readonly double a1;
    private readonly double a2;
    private double phase;
    private double x1;
    private double x2;
    private double y1;
    private double y2;
    private uint noiseSeed;

    public Voice(int midiNote, InstrumentPreset preset, int sampleRate)
    {
        MidiNote = midiNote;
        waveform = preset.Waveform;
        envelope = new AdsrEnvelope(preset.Attack, preset.Decay, preset.Sustain, preset.Release);
        var detuneRatio = Math.Pow(2.0, preset.Detune / 1200.0);
        frequency = 440.0 * Math.Pow(2.0, (midiNote - 69) / 12.0) * detuneRatio;
        noiseSeed = (uint)(midiNote * 747796405 + Environment.TickCount);

        var coefficients = CreateLowPass(sampleRate, preset.FilterCutoff, preset.FilterResonance);
        b0 = coefficients.B0;
        b1 = coefficients.B1;
        b2 = coefficients.B2;
        a1 = coefficients.A1;
        a2 = coefficients.A2;
    }

    public int MidiNote { get; }
    public bool IsFinished => envelope.IsOff;

    public void NoteOff(double? releaseSeconds = null)
    {
        envelope.NoteOff(releaseSeconds);
    }

    public float NextSample(int sampleRate)
    {
        var raw = waveform switch
        {
            SynthWaveform.Square => phase < 0.5 ? 1.0 : -1.0,
            SynthWaveform.Saw => 2.0 * phase - 1.0,
            SynthWaveform.Triangle => phase < 0.5 ? 4.0 * phase - 1.0 : -4.0 * phase + 3.0,
            SynthWaveform.Noise => NextNoise(),
            _ => Math.Sin(2.0 * Math.PI * phase)
        };

        phase += frequency / sampleRate;
        phase -= Math.Floor(phase);

        var filtered = b0 * raw + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
        x2 = x1;
        x1 = raw;
        y2 = y1;
        y1 = filtered;

        return (float)(filtered * envelope.Next(sampleRate));
    }

    private double NextNoise()
    {
        noiseSeed = 1664525u * noiseSeed + 1013904223u;
        return ((noiseSeed >> 8) / (double)0x00FFFFFF) * 2.0 - 1.0;
    }

    private static (double B0, double B1, double B2, double A1, double A2) CreateLowPass(
        int sampleRate,
        double cutoff,
        double resonance)
    {
        cutoff = Math.Clamp(cutoff, 20, sampleRate / 2.0 - 200);
        resonance = Math.Clamp(resonance, 0.1, 20);

        var omega = 2.0 * Math.PI * cutoff / sampleRate;
        var sin = Math.Sin(omega);
        var cos = Math.Cos(omega);
        var alpha = sin / (2.0 * resonance);

        var b0 = (1.0 - cos) / 2.0;
        var b1 = 1.0 - cos;
        var b2 = (1.0 - cos) / 2.0;
        var a0 = 1.0 + alpha;
        var a1 = -2.0 * cos;
        var a2 = 1.0 - alpha;

        return (b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0);
    }
}
