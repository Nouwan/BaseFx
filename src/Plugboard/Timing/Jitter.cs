namespace Plugboard;

public static class Jitter
{
    /// <summary>
    /// Returns random duration between 80% and 120% of <paramref name="interval"/>
    /// </summary>
    public static TimeSpan Jittered(TimeSpan interval)
    {
        long shortest = (long)Math.Floor(interval.TotalNanoseconds * 0.8);
        long longest = (long)Math.Ceiling(interval.TotalNanoseconds * 1.2);

        var nanoseconds = Random.Shared.NextInt64(shortest, longest);
        return TimeSpan.FromTicks(nanoseconds / TimeSpan.NanosecondsPerTick);
    }
}