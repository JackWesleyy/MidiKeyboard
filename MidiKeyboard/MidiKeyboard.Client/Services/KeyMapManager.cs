using System.Text.Json;
using MidiKeyboard.Client.Models;

namespace MidiKeyboard.Client.Services;

public sealed class KeyMapManager
{
    private static readonly Dictionary<string, Keys> KeyAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["["] = Keys.OemOpenBrackets,
        ["]"] = Keys.OemCloseBrackets,
        ["\\"] = Keys.OemPipe,
        ["-"] = Keys.OemMinus,
        ["="] = Keys.Oemplus,
        ["BACKSPACE"] = Keys.Back,
        ["BKSP"] = Keys.Back,
        ["ENTER"] = Keys.Enter,
        ["RETURN"] = Keys.Return
    };

    private readonly JsonSerializerOptions jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public KeyMapManager(string? baseDirectory = null)
    {
        BaseDirectory = baseDirectory ?? AppContext.BaseDirectory;
        KeyMapPath = Path.Combine(BaseDirectory, "keymap.json");
    }

    public string BaseDirectory { get; }
    public string KeyMapPath { get; }

    public KeyMap Load(out string? error)
    {
        error = null;

        if (!File.Exists(KeyMapPath))
        {
            var defaultMap = KeyMap.CreateDefault();
            Save(defaultMap);
            return defaultMap;
        }

        try
        {
            var json = File.ReadAllText(KeyMapPath);
            var keyMap = JsonSerializer.Deserialize<KeyMap>(json, jsonOptions) ?? KeyMap.CreateDefault();
            keyMap.Normalize();

            if (keyMap.Mappings.Count == 0)
            {
                keyMap = KeyMap.CreateDefault();
            }

            return keyMap;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            return KeyMap.CreateDefault();
        }
    }

    public void Save(KeyMap keyMap)
    {
        keyMap.Normalize();
        var json = JsonSerializer.Serialize(keyMap, jsonOptions);
        File.WriteAllText(KeyMapPath, json);
    }

    public KeyMap RestoreDefault()
    {
        var keyMap = KeyMap.CreateDefault();
        Save(keyMap);
        return keyMap;
    }

    public KeyMap RestoreLegacy()
    {
        var keyMap = KeyMap.CreateLegacy();
        Save(keyMap);
        return keyMap;
    }

    public static bool TryParseKey(string text, out Keys key)
    {
        key = Keys.None;
        text = (text ?? string.Empty).Trim().ToUpperInvariant();

        if (KeyAliases.TryGetValue(text, out key))
        {
            return true;
        }

        if (text.Length == 1)
        {
            var ch = text[0];
            if (ch is >= 'A' and <= 'Z')
            {
                key = Keys.A + (ch - 'A');
                return true;
            }

            if (ch is >= '0' and <= '9')
            {
                key = Keys.D0 + (ch - '0');
                return true;
            }
        }

        return Enum.TryParse(text, true, out key);
    }

    public static string KeyCodeToDisplay(Keys key)
    {
        key = key & Keys.KeyCode;

        return key switch
        {
            Keys.OemOpenBrackets => "[",
            Keys.OemCloseBrackets => "]",
            Keys.OemPipe => "\\",
            Keys.OemMinus => "-",
            Keys.Oemplus => "=",
            Keys.Back => "Backspace",
            Keys.Enter or Keys.Return => "Enter",
            >= Keys.A and <= Keys.Z => key.ToString(),
            >= Keys.D0 and <= Keys.D9 => ((int)(key - Keys.D0)).ToString(),
            _ => key.ToString()
        };
    }
}
