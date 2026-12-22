// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// The W scaling coefficients of a viewport, <c>VkViewportWScalingNV</c>.
/// </summary>
public partial struct ViewportWScalingNv
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ViewportWScalingNv"/> struct from a <see cref="Vector2"/>.
    /// </summary>
    /// <param name="value">
    /// The coefficients of the viewport W scaling: X becomes <see cref="Xcoeff"/>, Y becomes <see cref="Ycoeff"/>.
    /// </param>
    public ViewportWScalingNv(Vector2 value)
    {
        Xcoeff = value.X;
        Ycoeff = value.Y;
    }

    /// <summary>
    /// Converts this instance to a <see cref="Vector2"/>.
    /// </summary>
    /// <returns>
    /// A vector with <see cref="Xcoeff"/> as X and <see cref="Ycoeff"/> as Y.
    /// </returns>
    public readonly Vector2 ToVector2() => new(Xcoeff, Ycoeff);
}
