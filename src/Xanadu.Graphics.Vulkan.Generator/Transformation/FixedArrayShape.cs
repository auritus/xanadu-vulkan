// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// Shape of a C array field; <see cref="Columns"/> is 1 unless two-dimensional.
/// </summary>
/// <param name="Kind">
/// The kind of array.
/// </param>
/// <param name="Rows">
/// Number of elements, or of rows for a two-dimensional array.
/// </param>
/// <param name="Columns">
/// Number of columns of a two-dimensional array, else 1.
/// </param>
internal sealed record FixedArrayShape(FixedArrayKind Kind, int Rows, int Columns)
{
    /// <summary>
    /// Name of the shared type, e.g. <c>FixedArray16</c>, <c>FixedArray8x8</c> or <c>FixedUtf8String256</c>.
    /// </summary>
    public string TypeName => Kind switch
    {
        FixedArrayKind.Array2D => $"FixedArray{Rows}x{Columns}",
        FixedArrayKind.Utf8String => $"FixedUtf8String{Rows}",
        _ => $"FixedArray{Rows}",
    };

    /// <summary>
    /// The type of a field, e.g. <c>FixedArray16&lt;byte&gt;</c>; strings are not generic.
    /// </summary>
    /// <param name="element">
    /// The element type.
    /// </param>
    /// <returns>
    /// The C# type of the field.
    /// </returns>
    public string FieldType(string element) => Kind == FixedArrayKind.Utf8String ? TypeName : $"{TypeName}<{element}>";
}
