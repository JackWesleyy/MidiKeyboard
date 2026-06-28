using System.Text.Json.Serialization;

namespace MidiKeyboard.Client.Models;

public enum InstrumentPresetType
{
    Synth,
    SoundFont
}

public enum SynthWaveform
{
    Sine,
    Square,
    Saw,
    Triangle,
    Noise
}

public sealed class InstrumentPreset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New Preset";
    public InstrumentPresetType Type { get; set; } = InstrumentPresetType.Synth;
    public double Volume { get; set; } = 0.35;
    public double Attack { get; set; } = 0.02;
    public double Decay { get; set; } = 0.2;
    public double Sustain { get; set; } = 0.8;
    public double Release { get; set; } = 0.25;
    public SynthWaveform Waveform { get; set; } = SynthWaveform.Sine;
    public double FilterCutoff { get; set; } = 12000;
    public double FilterResonance { get; set; } = 0.7;
    public double ReverbAmount { get; set; } = 0.05;
    public double ChorusAmount { get; set; }
    public double Detune { get; set; }
    public double Portamento { get; set; }
    public string SoundFontPath { get; set; } = string.Empty;
    public int Bank { get; set; }
    public int Program { get; set; }
    public string Description { get; set; } = string.Empty;

    [JsonIgnore]
    public string DisplayName => Name;

    public InstrumentPreset Clone()
    {
        return new InstrumentPreset
        {
            Id = Id,
            Name = Name,
            Type = Type,
            Volume = Volume,
            Attack = Attack,
            Decay = Decay,
            Sustain = Sustain,
            Release = Release,
            Waveform = Waveform,
            FilterCutoff = FilterCutoff,
            FilterResonance = FilterResonance,
            ReverbAmount = ReverbAmount,
            ChorusAmount = ChorusAmount,
            Detune = Detune,
            Portamento = Portamento,
            SoundFontPath = SoundFontPath,
            Bank = Bank,
            Program = Program,
            Description = Description
        };
    }

    public InstrumentPreset CloneAsNew(string? name = null)
    {
        var clone = Clone();
        clone.Id = Guid.NewGuid().ToString("N");
        clone.Name = string.IsNullOrWhiteSpace(name) ? $"{Name} Copy" : name;
        return clone;
    }

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            Id = Guid.NewGuid().ToString("N");
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            Name = "Untitled Preset";
        }

        Volume = Clamp(Volume, 0, 1);
        Attack = Clamp(Attack, 0.001, 5);
        Decay = Clamp(Decay, 0, 5);
        Sustain = Clamp(Sustain, 0, 1);
        Release = Clamp(Release, 0.001, 5);
        FilterCutoff = Clamp(FilterCutoff, 20, 20000);
        FilterResonance = Clamp(FilterResonance, 0.1, 20);
        ReverbAmount = Clamp(ReverbAmount, 0, 1);
        ChorusAmount = Clamp(ChorusAmount, 0, 1);
        Detune = Clamp(Detune, -50, 50);
        Portamento = Clamp(Portamento, 0, 1);
        Bank = Math.Clamp(Bank, 0, 127);
        Program = Math.Clamp(Program, 0, 127);
        SoundFontPath ??= string.Empty;
        Description ??= string.Empty;
    }

    private static double Clamp(double value, double min, double max)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return min;
        }

        return Math.Min(max, Math.Max(min, value));
    }
}
