// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// A clear color for floating-point, signed integer or unsigned integer formats, <c>VkClearColorValue</c>.
/// </summary>
public partial struct ClearColorValue
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClearColorValue"/> struct with a floating-point color.
    /// </summary>
    /// <param name="color">
    /// The color R, G, B and A as X, Y, Z and W; stored in <see cref="Float32"/>.
    /// </param>
    public ClearColorValue(Vector4 color)
    {
        Float32Vector = color;
    }

    /// <summary>
    /// Gets or sets <see cref="Float32"/> as a <see cref="Vector4"/>: the color for floating-point and normalized
    /// formats.
    /// </summary>
    /// <value>
    /// The four elements of <see cref="Float32"/> as X, Y, Z and W.
    /// </value>
    public Vector4 Float32Vector
    {
        readonly get => Unsafe.BitCast<FixedArray4<float>, Vector4>(Float32);
        set => Float32 = Unsafe.BitCast<Vector4, FixedArray4<float>>(value);
    }
}
