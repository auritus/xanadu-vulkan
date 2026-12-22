// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// A debug marker region or insertion, <c>VkDebugMarkerMarkerInfoEXT</c>.
/// </summary>
public unsafe partial struct DebugMarkerMarkerInfoExt
{
    /// <summary>
    /// Gets or sets <see cref="Color"/> as a <see cref="Vector4"/>: the marker color R, G, B and A, each from 0.0
    /// to 1.0.
    /// </summary>
    /// <value>
    /// The four elements of <see cref="Color"/> as X, Y, Z and W.
    /// </value>
    public Vector4 ColorVector
    {
        readonly get => Unsafe.BitCast<FixedArray4<float>, Vector4>(Color);
        set => Color = Unsafe.BitCast<Vector4, FixedArray4<float>>(value);
    }
}
