// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// The color blend state of a graphics pipeline, <c>VkPipelineColorBlendStateCreateInfo</c>.
/// </summary>
public unsafe partial struct PipelineColorBlendStateCreateInfo
{
    /// <summary>
    /// Gets or sets <see cref="BlendConstants"/> as a <see cref="Vector4"/>: the blend constants R, G, B and A.
    /// </summary>
    /// <value>
    /// The four elements of <see cref="BlendConstants"/> as X, Y, Z and W.
    /// </value>
    public Vector4 BlendConstantsVector
    {
        readonly get => Unsafe.BitCast<FixedArray4<float>, Vector4>(BlendConstants);
        set => BlendConstants = Unsafe.BitCast<Vector4, FixedArray4<float>>(value);
    }
}
