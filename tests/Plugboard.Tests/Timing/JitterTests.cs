using NUnit.Framework;

namespace Plugboard.Tests;

internal sealed class JitterTests
{
    [Test]
    public void Jittered_WithInterval_ShouldStayWithinTwentyPercent()
    {
        // Arrange
        var interval = TimeSpan.FromSeconds(10);

        // Act
        TimeSpan[] jittered = [.. Enumerable.Range(0, 1000).Select(_ => Jitter.Jittered(interval))];

        // Assert
        Assert.That(jittered, Has.All.InRange(TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(12)));
    }

    [Test]
    public void Jittered_WhenCalledRepeatedly_ShouldVary()
    {
        // Arrange
        var interval = TimeSpan.FromSeconds(10);

        // Act
        TimeSpan[] jittered = [.. Enumerable.Range(0, 1000).Select(_ => Jitter.Jittered(interval))];

        // Assert
        Assert.That(jittered.Distinct().Count(), Is.GreaterThan(1));
    }
}