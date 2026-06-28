using MidiKeyboard.Client.Models;

namespace MidiKeyboard.Client.Audio;

public interface IAudioEngine : IDisposable
{
    string? StatusMessage { get; }
    void ApplyPreset(InstrumentPreset preset);
    void NoteOn(int midiNote, int velocity = 100);
    void NoteOff(int midiNote);
    void AllNotesOff(bool immediate = false);
}
