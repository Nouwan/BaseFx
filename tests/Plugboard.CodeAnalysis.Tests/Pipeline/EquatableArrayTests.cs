using System.Collections.Immutable;
using NUnit.Framework;

namespace Plugboard.CodeAnalysis.Tests;

internal sealed class EquatableArrayTests
{
    [Test]
    public void Equals_WithSameItemsInDifferentArrays_ShouldBeEqual()
    {
        // Arrange
        EquatableArray<string> left = ImmutableArray.Create("a", "b").AsEquatableArray();
        EquatableArray<string> right = ImmutableArray.Create("a", "b").AsEquatableArray();

        // Act
        bool equal = left.Equals(right);

        // Assert
        Assert.That(equal, Is.True);
        Assert.That(left == right, Is.True);
        Assert.That(left.GetHashCode(), Is.EqualTo(right.GetHashCode()));
    }

    [Test]
    public void Equals_WithDifferentItems_ShouldNotBeEqual()
    {
        // Arrange
        EquatableArray<string> left = ImmutableArray.Create("a", "b").AsEquatableArray();
        EquatableArray<string> right = ImmutableArray.Create("a", "c").AsEquatableArray();

        // Act
        bool equal = left.Equals(right);

        // Assert
        Assert.That(equal, Is.False);
        Assert.That(left != right, Is.True);
    }

    [Test]
    public void Equals_WithSameItemsInDifferentOrder_ShouldNotBeEqual()
    {
        // Arrange
        EquatableArray<string> left = ImmutableArray.Create("a", "b").AsEquatableArray();
        EquatableArray<string> right = ImmutableArray.Create("b", "a").AsEquatableArray();

        // Act
        bool equal = left.Equals(right);

        // Assert
        Assert.That(equal, Is.False);
    }

    [Test]
    public void Default_WhenEnumerated_ShouldBeEmpty()
    {
        // Arrange
        EquatableArray<string> array = default;

        // Act
        string[] items = [.. array];

        // Assert
        Assert.That(items, Is.Empty);
        Assert.That(array.Equals(ImmutableArray<string>.Empty.AsEquatableArray()), Is.True);
        Assert.That(array.GetHashCode(), Is.Zero);
    }

    [Test]
    public void Conversion_FromAndToImmutableArray_ShouldKeepItems()
    {
        // Arrange
        ImmutableArray<string> source = ["a", "b"];

        // Act
        EquatableArray<string> array = source;
        ImmutableArray<string> roundTripped = array;

        // Assert
        Assert.That(roundTripped, Is.EqualTo(source));
    }
}