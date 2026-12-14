/// <summary>
/// Reusable easing curves for reel motion. Each curve starts at 0 and
/// finishes exactly at 1 so reels always land on a symbol boundary.
/// </summary>
public static class ReelEasing
{
    public static float Standard(float t)
    {
        t = Clamp01(t);

        // Smooth start, fast middle, smooth stop using cubic easing
        if (t < 0.15f)
        {
            float u = t / 0.15f;
            return 0.05f * u * u * u;
        }

        if (t < 0.65f)
        {
            float u = (t - 0.15f) / 0.5f;
            return 0.05f + 0.65f * u;
        }

        float settle = (t - 0.65f) / 0.35f;
        float smooth = settle * settle * (3f - 2f * settle);
        return 0.7f + 0.3f * smooth;
    }

    public static float Anticipate(float t)
    {
        t = Clamp01(t);

        // Used for the final reel when the first two already match.
        if (t < 0.4f)
        {
            return Standard(t / 0.4f) * 0.72f;
        }

        float u = (t - 0.4f) / 0.6f;
        float inverse = 1f - u;
        return 0.72f + 0.28f * (1f - inverse * inverse * inverse * inverse);
    }

    private static float Clamp01(float value)
    {
        if (value < 0f) return 0f;
        if (value > 1f) return 1f;
        return value;
    }
}
