// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// The kinds of shared inline array types.
/// </summary>
internal enum FixedArrayKind
{
    /// <summary>
    /// <c>T[N]</c>: <c>FixedArrayN&lt;T&gt;</c>.
    /// </summary>
    Array,

    /// <summary>
    /// <c>T[R][C]</c>: <c>FixedArrayRxC&lt;T&gt;</c>, with a <c>[row, column]</c> indexer.
    /// </summary>
    Array2D,

    /// <summary>
    /// <c>char[N]</c>: <c>FixedUtf8StringN</c>, with <c>AsSpan()</c> and <c>ToString()</c>.
    /// </summary>
    Utf8String,
}
