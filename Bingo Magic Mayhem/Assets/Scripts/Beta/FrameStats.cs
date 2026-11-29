using System;

// Frame-time summary for the Tester Report: how smoothly a round ran on the tester's phone. No device identifiers.
public sealed class FrameStats
{
    public const float SlowFrameSeconds = 1f / 30f + 0.005f; // anything slower than ~30 fps

    private int frames;
    private int slowFrames;
    private double totalSeconds;
    private float worstSeconds;

    public int Frames => frames;

    public void Reset()
    {
        frames = 0;
        slowFrames = 0;
        totalSeconds = 0;
        worstSeconds = 0f;
    }

    public void Add(float deltaSeconds)
    {
        if (deltaSeconds <= 0f || deltaSeconds > 2f)
        {
            return; // ignore pauses, app switches and loading hitches
        }

        frames++;
        totalSeconds += deltaSeconds;
        worstSeconds = Math.Max(worstSeconds, deltaSeconds);
        if (deltaSeconds > SlowFrameSeconds)
        {
            slowFrames++;
        }
    }

    public float AverageFps => totalSeconds > 0 ? (float)(frames / totalSeconds) : 0f;

    public float SlowFramePercent => frames > 0 ? slowFrames * 100f / frames : 0f;

    public string Summary(string label)
    {
        if (frames == 0)
        {
            return $"perf {label}: no frames";
        }

        return $"perf {label}: avg {AverageFps:0} fps, {SlowFramePercent:0}% slow frames, worst {worstSeconds * 1000f:0} ms";
    }
}
