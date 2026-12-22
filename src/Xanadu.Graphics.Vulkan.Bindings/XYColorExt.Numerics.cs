// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// A chromaticity coordinate, <c>VkXYColorEXT</c>.
/// </summary>
public partial struct XYColorExt
{
    /// <summary>
    /// Initializes a new instance of the <see cref="XYColorExt"/> struct from a <see cref="Vector2"/>.
    /// </summary>
    /// <param name="value">
    /// The chromaticity coordinates: X becomes <see cref="X"/>, Y becomes <see cref="Y"/>.
    /// </param>
    public XYColorExt(Vector2 value)
    {
        X = value.X;
        Y = value.Y;
    }

    /// <summary>
    /// Converts this instance to a <see cref="Vector2"/>.
    /// </summary>
    /// <returns>
    /// A vector with <see cref="X"/> as X and <see cref="Y"/> as Y.
    /// </returns>
    public readonly Vector2 ToVector2() => new(X, Y);
}
