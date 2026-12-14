using NUnit.Framework;

namespace Plugboard.Tests;

internal sealed class BackoffTests
{
    private static readonly TimeSpan First = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Last = TimeSpan.FromMinutes(1);

    [TestCase(1, 1)]
    [TestCase(2, 5)]
    [TestCase(3, 60)]
    public void Delay_WithFailuresInsideTable_ShouldReturnMatchingDelay(int failures, int expectedSeconds)
    {
        // Arrange
        var backoff = new Backoff(First, Second, Last);

        // Act
        TimeSpan delay = backoff.Delay(failures);

        // Assert
        Assert.That(delay, Is.EqualTo(TimeSpan.FromSeconds(expectedSeconds)));
    }

    [TestCase(4)]
    [TestCase(int.MaxValue)]
    public void Delay_WithFailuresPastEndOfTable_ShouldReturnLastDelay(int failures)
    {
        // Arrange
        var backoff = new Backoff(First, Second, Last);

        // Act
        TimeSpan delay = backoff.Delay(failures);

        // Assert
        Assert.That(delay, Is.EqualTo(Last));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MinValue)]
    public void Delay_WithoutFailures_ShouldReturnFirstDelay(int failures)
    {
        // Arrange
        var backoff = new Backoff(First, Second, Last);

        // Act
        TimeSpan delay = backoff.Delay(failures);

        // Assert
        Assert.That(delay, Is.EqualTo(First));
    }

    [Test]
    public void Constructor_WithoutDelays_ShouldThrow()
    {
        // Act
        static void Create() => _ = new Backoff();

        // Assert
        Assert.That(Create, Throws.ArgumentException.With.Message.Contains("At least one delay is required"));
    }

    [Test]
    public void Constructor_WithNull_ShouldThrow()
    {
        // Act
        static void Create() => _ = new Backoff(null!);

        // Assert
        Assert.That(Create, Throws.ArgumentNullException);
    }

    [Test]
    public void Delay_WhenCallerChangesItsArray_ShouldKeepOriginalDelay()
    {
        // Arrange
        TimeSpan[] delays = [First, Second];
        var backoff = new Backoff(delays);
        delays[0] = Last;

        // Act
        TimeSpan delay = backoff.Delay(1);

        // Assert
        Assert.That(delay, Is.EqualTo(First));
    }
}