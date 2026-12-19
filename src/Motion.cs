using System;

// The overlay renders exactly one frame, or yields the whole window to Codex.
static class Motion
{
    public static readonly int[] Frames =
    {
        6,
        7,
        8,
        9,
        8,
        9,
        10,
        11,
        12,
        13,
        14
    };
    public static readonly int[] Times =
    {
        120,
        130,
        130,
        120,
        100,
        140,
        190,
        180,
        160,
        160,
        210
    };
    public const int TidyMs = 1640;
    public const int SitMs = 180;
    public const int TotalImages = 17;
    public static int Tidy(long elapsed)
    {
        if (elapsed < 0)
            return -1;
        for (int i = 0; i < Frames.Length; i++)
        {
            if (elapsed < Times[i])
                return Frames[i];
            elapsed -= Times[i];
        }

        return -1;
    }

    public static int Frame(long now, long resume, long loopStart, bool work, bool suppressed)
    {
        if (suppressed)
            return -1;
        long elapsed = now - resume;
        if (resume >= 0 && elapsed >= 0 && elapsed < TidyMs)
            return Tidy(elapsed);
        if (!work)
            return -1;
        if (resume >= 0 && elapsed >= TidyMs && elapsed < TidyMs + SitMs)
            return elapsed < TidyMs + 80 ? 15 : 16;
        long start = Math.Max(loopStart, resume >= 0 ? resume + TidyMs + SitMs : 0);
        return Math.Min(5, (int)(Math.Max(0, now - start) % 820) / 120);
    }
}
