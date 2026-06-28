namespace MidiKeyboard.Client.Audio;

internal enum AdsrStage
{
    Attack,
    Decay,
    Sustain,
    Release,
    Off
}

internal sealed class AdsrEnvelope
{
    private readonly double attack;
    private readonly double decay;
    private readonly double sustain;
    private double release;
    private double level;
    private double releaseStartLevel;
    private AdsrStage stage = AdsrStage.Attack;

    public AdsrEnvelope(double attack, double decay, double sustain, double release)
    {
        this.attack = Math.Max(0.001, attack);
        this.decay = Math.Max(0, decay);
        this.sustain = Math.Clamp(sustain, 0, 1);
        this.release = Math.Max(0.001, release);
    }

    public bool IsOff => stage == AdsrStage.Off;

    public void NoteOff(double? releaseOverride = null)
    {
        if (stage == AdsrStage.Off || stage == AdsrStage.Release)
        {
            return;
        }

        if (releaseOverride.HasValue)
        {
            release = Math.Clamp(releaseOverride.Value, 0.001, 5.0);
        }

        releaseStartLevel = level;
        stage = AdsrStage.Release;
    }

    public float Next(int sampleRate)
    {
        switch (stage)
        {
            case AdsrStage.Attack:
                level += 1.0 / (attack * sampleRate);
                if (level >= 1)
                {
                    level = 1;
                    stage = decay <= 0 ? AdsrStage.Sustain : AdsrStage.Decay;
                }

                break;

            case AdsrStage.Decay:
                level -= (1.0 - sustain) / Math.Max(1.0, decay * sampleRate);
                if (level <= sustain)
                {
                    level = sustain;
                    stage = AdsrStage.Sustain;
                }

                break;

            case AdsrStage.Sustain:
                level = sustain;
                break;

            case AdsrStage.Release:
                level -= releaseStartLevel / Math.Max(1.0, release * sampleRate);
                if (level <= 0)
                {
                    level = 0;
                    stage = AdsrStage.Off;
                }

                break;

            case AdsrStage.Off:
                level = 0;
                break;
        }

        return (float)level;
    }
}
