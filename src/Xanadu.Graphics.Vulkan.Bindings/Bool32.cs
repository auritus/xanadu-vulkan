// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// Represents a <c>VkBool32</c>: a 32-bit Boolean value that is 1 for <see langword="true"/> and 0 for
/// <see langword="false"/>.
/// </summary>
/// <remarks>
/// Converts implicitly to and from <see cref="bool"/>. Any nonzero value from native code counts as
/// <see langword="true"/>.
/// </remarks>
public readonly struct Bool32 : IEquatable<Bool32>
{
    /// <summary>
    /// Represents the value <see langword="true"/> (1).
    /// </summary>
    public static readonly Bool32 True = new(true);

    /// <summary>
    /// Represents the value <see langword="false"/> (0).
    /// </summary>
    public static readonly Bool32 False = new(false);

    /// <summary>
    /// Initializes a new instance of the <see cref="Bool32"/> structure.
    /// </summary>
    /// <param name="value">
    /// The Boolean value to represent.
    /// </param>
    public Bool32(bool value) => Value = value ? 1u : 0u;

    /// <summary>
    /// Gets the raw 32-bit value.
    /// </summary>
    public uint Value { get; }

    /// <summary>
    /// Converts a <see cref="Bool32"/> to a <see cref="bool"/>.
    /// </summary>
    /// <param name="value">
    /// The value to convert.
    /// </param>
    public static implicit operator bool(Bool32 value) => value.Value != 0;

    /// <summary>
    /// Converts a <see cref="bool"/> to a <see cref="Bool32"/>.
    /// </summary>
    /// <param name="value">
    /// The value to convert.
    /// </param>
    public static implicit operator Bool32(bool value) => new(value);

    /// <summary>
    /// Determines whether two values represent the same Boolean value.
    /// </summary>
    /// <param name="left">
    /// The first value to compare.
    /// </param>
    /// <param name="right">
    /// The second value to compare.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if both are true or both are false; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator ==(Bool32 left, Bool32 right) => left.Equals(right);

    /// <summary>
    /// Determines whether two values represent different Boolean values.
    /// </summary>
    /// <param name="left">
    /// The first value to compare.
    /// </param>
    /// <param name="right">
    /// The second value to compare.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if one is true and the other is false; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator !=(Bool32 left, Bool32 right) => !left.Equals(right);

    /// <summary>
    /// Creates a <see cref="Bool32"/> from a <see cref="bool"/>.
    /// </summary>
    /// <param name="value">
    /// The value to convert.
    /// </param>
    /// <returns>
    /// <see cref="True"/> or <see cref="False"/>.
    /// </returns>
    public static Bool32 FromBoolean(bool value) => new(value);

    /// <summary>
    /// Converts this value to a <see cref="bool"/>.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if <see cref="Value"/> is nonzero; otherwise, <see langword="false"/>.
    /// </returns>
    public bool ToBoolean() => Value != 0;

    /// <summary>
    /// Determines whether this value and another represent the same Boolean value.
    /// </summary>
    /// <param name="other">
    /// The value to compare with.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if both are true or both are false; otherwise, <see langword="false"/>.
    /// </returns>
    public bool Equals(Bool32 other) => ToBoolean() == other.ToBoolean();

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Bool32 other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => ToBoolean().GetHashCode();

    /// <summary>
    /// Returns <c>True</c> or <c>False</c>, like <see cref="bool.ToString()"/>.
    /// </summary>
    /// <returns>
    /// The string representation of the Boolean value.
    /// </returns>
    public override string ToString() => ToBoolean().ToString();
}
