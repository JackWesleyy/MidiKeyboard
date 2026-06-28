using System;
using System.Collections.Generic;
using NAudio.Wave;

namespace MidiKeyboard.Server
{
    public class SynthEngine : ISampleProvider
    {
        private class Voice
        {
            public int MidiNote;
            public double Frequency;
            public double Phase;
            public double AgeSeconds;
            public float Level;
            public bool Releasing;
        }

        private readonly object lockObj = new object();
        private readonly Dictionary<int, Voice> voices = new Dictionary<int, Voice>();
        private readonly int sampleRate = 44100;

        public WaveFormat WaveFormat { get; private set; }

        public string Preset { get; set; }
        public float Volume { get; set; }
        public float AttackSeconds { get; set; }
        public float ReleaseSeconds { get; set; }

        public SynthEngine()
        {
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
            Preset = "sine";
            Volume = 0.35f;
            AttackSeconds = 0.02f;
            ReleaseSeconds = 0.25f;
        }

        public void NoteOn(int midiNote)
        {
            lock (lockObj)
            {
                double freq = 440.0 * Math.Pow(2.0, (midiNote - 69) / 12.0);

                voices[midiNote] = new Voice
                {
                    MidiNote = midiNote,
                    Frequency = freq,
                    Phase = 0,
                    AgeSeconds = 0,
                    Level = 0,
                    Releasing = false
                };
            }
        }

        public void NoteOff(int midiNote)
        {
            lock (lockObj)
            {
                if (voices.ContainsKey(midiNote))
                {
                    voices[midiNote].Releasing = true;
                }
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            lock (lockObj)
            {
                List<int> removeList = new List<int>();

                for (int i = 0; i < count; i++)
                {
                    float sample = 0;

                    foreach (Voice voice in voices.Values)
                    {
                        voice.AgeSeconds += 1.0 / sampleRate;

                        if (voice.Releasing)
                        {
                            float step = 1.0f / Math.Max(1, sampleRate * ReleaseSeconds);
                            voice.Level -= step;

                            if (voice.Level <= 0)
                            {
                                removeList.Add(voice.MidiNote);
                                continue;
                            }
                        }
                        else
                        {
                            float attack = GetPresetAttack();
                            float step = 1.0f / Math.Max(1, sampleRate * attack);
                            voice.Level += step;

                            if (voice.Level > 1)
                            {
                                voice.Level = 1;
                            }
                        }

                        float env = GetPresetEnvelope(voice);
                        sample += GeneratePresetWave(voice) * voice.Level * env;
                    }

                    sample *= Volume;

                    if (sample > 1) sample = 1;
                    if (sample < -1) sample = -1;

                    buffer[offset + i] = sample;

                    foreach (int note in removeList)
                    {
                        voices.Remove(note);
                    }

                    removeList.Clear();
                }

                return count;
            }
        }

        private float GetPresetAttack()
        {
            if (Preset == "piano") return 0.005f;
            if (Preset == "trumpet") return 0.08f;
            if (Preset == "organ") return 0.02f;
            if (Preset == "bass") return 0.01f;

            return AttackSeconds;
        }

        private float GetPresetEnvelope(Voice voice)
        {
            double t = voice.AgeSeconds;

            if (Preset == "piano")
            {
                return (float)(0.95 * Math.Exp(-2.8 * t) + 0.08 * Math.Exp(-0.35 * t));
            }

            if (Preset == "trumpet")
            {
                return 0.9f;
            }

            if (Preset == "organ")
            {
                return 0.8f;
            }

            if (Preset == "bass")
            {
                return (float)(0.8 * Math.Exp(-0.8 * t) + 0.25);
            }

            return 1.0f;
        }

        private float GeneratePresetWave(Voice voice)
        {
            double value;

            if (Preset == "piano")
            {
                value =
                    0.75 * Sine(voice.Phase) +
                    0.22 * Sine(voice.Phase * 2.01) +
                    0.12 * Sine(voice.Phase * 3.02) +
                    0.05 * Sine(voice.Phase * 4.03);
            }
            else if (Preset == "trumpet")
            {
                double vibrato = Math.Sin(2.0 * Math.PI * 5.5 * voice.AgeSeconds) * 0.004;

                value =
                    0.55 * Saw(Wrap(voice.Phase + vibrato)) +
                    0.25 * Square(Wrap(voice.Phase * 2.0 + vibrato)) +
                    0.12 * Sine(voice.Phase * 3.0);
            }
            else if (Preset == "organ")
            {
                value =
                    0.60 * Sine(voice.Phase) +
                    0.35 * Sine(voice.Phase * 2.0) +
                    0.25 * Sine(voice.Phase * 3.0);
            }
            else if (Preset == "bass")
            {
                value =
                    0.70 * Triangle(voice.Phase) +
                    0.30 * Sine(voice.Phase * 0.5);
            }
            else if (Preset == "square")
            {
                value = Square(voice.Phase);
            }
            else if (Preset == "saw")
            {
                value = Saw(voice.Phase);
            }
            else if (Preset == "triangle")
            {
                value = Triangle(voice.Phase);
            }
            else
            {
                value = Sine(voice.Phase);
            }

            voice.Phase += voice.Frequency / sampleRate;

            while (voice.Phase >= 1.0)
            {
                voice.Phase -= 1.0;
            }

            return (float)value;
        }

        private double Sine(double phase)
        {
            return Math.Sin(2.0 * Math.PI * phase);
        }

        private double Square(double phase)
        {
            phase = Wrap(phase);
            return phase < 0.5 ? 1.0 : -1.0;
        }

        private double Saw(double phase)
        {
            phase = Wrap(phase);
            return 2.0 * phase - 1.0;
        }

        private double Triangle(double phase)
        {
            phase = Wrap(phase);

            if (phase < 0.5)
            {
                return 4.0 * phase - 1.0;
            }

            return -4.0 * phase + 3.0;
        }

        private double Wrap(double phase)
        {
            phase = phase % 1.0;

            if (phase < 0)
            {
                phase += 1.0;
            }

            return phase;
        }
    }
}