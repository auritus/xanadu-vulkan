// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// A sample location in a pixel, <c>VkSampleLocationEXT</c>.
/// </summary>
public partial struct SampleLocationExt
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SampleLocationExt"/> struct from a <see cref="Vector2"/>.
    /// </summary>
    /// <param name="value">
    /// The sample location, each coordinate from 0.0 to 1.0: X becomes <see cref="X"/>, Y becomes <see cref="Y"/>.
    /// </param>
    public SampleLocationExt(Vector2 value)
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
