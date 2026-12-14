namespace Plugboard;

/// <summary>
/// A fixed table of delays to wait after consecutive failures.
/// </summary>
public sealed class Backoff
{
    private readonly TimeSpan[] _delays;

    /// <param name="delays">The delay after the first failure, the second failure, and so on.</param>
    public Backoff(params TimeSpan[] delays)
    {
        ArgumentNullException.ThrowIfNull(delays);

        if (delays.Length == 0)
        {
            throw new ArgumentException("At least one delay is required.", nameof(delays));
        }

        _delays = [.. delays];
    }

    /// <summary>
    /// Returns the delay to wait after <paramref name="failures"/> consecutive failures.
    /// </summary>
    /// <param name="failures">Count of consecutive failures</param>
    /// <returns>TimeSpan with the duration to backoff for this failure</returns>
    public TimeSpan Delay(int failures)
    {
        int index = Math.Clamp(failures - 1, 0, _delays.Length - 1);
        return _delays[index];
    }
}