using System.Text.Json;
using System.Text.Json.Serialization;
using MidiKeyboard.Client.Models;

namespace MidiKeyboard.Client.Services;

public sealed class PresetManager
{
    private readonly JsonSerializerOptions jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public PresetManager(string? baseDirectory = null)
    {
        BaseDirectory = baseDirectory ?? AppContext.BaseDirectory;
        PresetDirectory = Path.Combine(BaseDirectory, "presets");
        SoundFontDirectory = Path.Combine(BaseDirectory, "soundfonts");
    }

    public string BaseDirectory { get; }
    public string PresetDirectory { get; }
    public string SoundFontDirectory { get; }

    public List<InstrumentPreset> LoadPresets(out List<string> errors)
    {
        errors = new List<string>();
        Directory.CreateDirectory(PresetDirectory);
        Directory.CreateDirectory(SoundFontDirectory);

        if (!Directory.EnumerateFiles(PresetDirectory, "*.json").Any())
        {
            CreateDefaultPresets();
        }

        var presets = new List<InstrumentPreset>();

        foreach (var file in Directory.EnumerateFiles(PresetDirectory, "*.json").OrderBy(path => path))
        {
            try
            {
                var preset = ReadPreset(file);
                preset.Normalize();
                presets.Add(preset);
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                errors.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }

        if (presets.Count == 0)
        {
            presets.Add(CreateBasicSine());
            SavePreset(presets[0]);
        }

        return presets.OrderBy(preset => preset.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public void SavePreset(InstrumentPreset preset)
    {
        Directory.CreateDirectory(PresetDirectory);
        preset.Normalize();
        var json = JsonSerializer.Serialize(preset, jsonOptions);
        File.WriteAllText(GetPresetPath(preset.Id), json);
    }

    public void DeletePreset(InstrumentPreset preset)
    {
        var path = GetPresetPath(preset.Id);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    public InstrumentPreset ImportPreset(string sourcePath, IEnumerable<InstrumentPreset> existingPresets)
    {
        var preset = ReadPreset(sourcePath);
        preset.Normalize();

        var existingIds = new HashSet<string>(
            existingPresets.Select(existing => existing.Id),
            StringComparer.OrdinalIgnoreCase);

        if (existingIds.Contains(preset.Id) || File.Exists(GetPresetPath(preset.Id)))
        {
            preset.Id = Guid.NewGuid().ToString("N");
            preset.Name = $"{preset.Name} Imported";
        }

        SavePreset(preset);
        return preset;
    }

    public void ExportPreset(InstrumentPreset preset, string destinationPath)
    {
        preset.Normalize();
        var json = JsonSerializer.Serialize(preset, jsonOptions);
        File.WriteAllText(destinationPath, json);
    }

    public string ImportSoundFont(string sourcePath)
    {
        Directory.CreateDirectory(SoundFontDirectory);

        var fileName = Path.GetFileName(sourcePath);
        var destinationPath = Path.Combine(SoundFontDirectory, fileName);

        if (Path.GetFullPath(sourcePath).Equals(Path.GetFullPath(destinationPath), StringComparison.OrdinalIgnoreCase))
        {
            return destinationPath;
        }

        var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var index = 1;

        while (File.Exists(destinationPath))
        {
            destinationPath = Path.Combine(SoundFontDirectory, $"{nameWithoutExtension}_{index}{extension}");
            index++;
        }

        File.Copy(sourcePath, destinationPath);
        return destinationPath;
    }

    private InstrumentPreset ReadPreset(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<InstrumentPreset>(json, jsonOptions)
            ?? throw new JsonException("Preset JSON is empty.");
    }

    private void CreateDefaultPresets()
    {
        foreach (var preset in CreateDefaults())
        {
            SavePreset(preset);
        }
    }

    private string GetPresetPath(string id)
    {
        return Path.Combine(PresetDirectory, $"{id}.json");
    }

    private static IEnumerable<InstrumentPreset> CreateDefaults()
    {
        yield return CreateBasicSine();

        yield return new InstrumentPreset
        {
            Name = "Soft Piano Synth",
            Waveform = SynthWaveform.Sine,
            Volume = 0.42,
            Attack = 0.006,
            Decay = 0.75,
            Sustain = 0.32,
            Release = 0.85,
            FilterCutoff = 5200,
            FilterResonance = 0.7,
            ReverbAmount = 0.28,
            ChorusAmount = 0.08,
            Description = "Gentle synthetic piano-like tone."
        };

        yield return new InstrumentPreset
        {
            Name = "Bright Saw Lead",
            Waveform = SynthWaveform.Saw,
            Volume = 0.32,
            Attack = 0.015,
            Decay = 0.12,
            Sustain = 0.86,
            Release = 0.18,
            FilterCutoff = 14500,
            FilterResonance = 1.2,
            ReverbAmount = 0.16,
            ChorusAmount = 0.22,
            Detune = 7,
            Description = "Clear monophonic-style lead, still polyphonic."
        };

        yield return new InstrumentPreset
        {
            Name = "Organ Synth",
            Waveform = SynthWaveform.Square,
            Volume = 0.3,
            Attack = 0.025,
            Decay = 0,
            Sustain = 0.95,
            Release = 0.18,
            FilterCutoff = 9000,
            FilterResonance = 0.6,
            ChorusAmount = 0.18,
            ReverbAmount = 0.12,
            Description = "Steady square-wave organ pad."
        };

        yield return new InstrumentPreset
        {
            Name = "Bass Synth",
            Waveform = SynthWaveform.Triangle,
            Volume = 0.48,
            Attack = 0.005,
            Decay = 0.2,
            Sustain = 0.72,
            Release = 0.16,
            FilterCutoff = 900,
            FilterResonance = 1.8,
            ReverbAmount = 0.03,
            ChorusAmount = 0.02,
            Detune = -4,
            Description = "Rounded low-end synth bass."
        };
    }

    private static InstrumentPreset CreateBasicSine()
    {
        return new InstrumentPreset
        {
            Name = "Basic Sine",
            Waveform = SynthWaveform.Sine,
            Volume = 0.35,
            Attack = 0.02,
            Decay = 0.08,
            Sustain = 0.85,
            Release = 0.25,
            FilterCutoff = 18000,
            FilterResonance = 0.7,
            Description = "Clean sine wave starter preset."
        };
    }
}
