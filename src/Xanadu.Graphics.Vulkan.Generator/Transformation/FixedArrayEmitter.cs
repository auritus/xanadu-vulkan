// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Globalization;
using System.Text;

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// Writes the inline array types shared by all C array fields, instead of one nested type per field.
/// Only the shapes that occur are emitted, so they follow the headers.
/// </summary>
internal static class FixedArrayEmitter
{
    /// <summary>
    /// Name of the emitted file.
    /// </summary>
    public const string FileName = "FixedArrays.cs";

    /// <summary>
    /// Writes the inline array types.
    /// </summary>
    /// <param name="shapes">
    /// The shapes that occur in the bindings.
    /// </param>
    /// <param name="ns">
    /// Namespace of the bindings.
    /// </param>
    /// <param name="header">
    /// The first lines of every generated file.
    /// </param>
    /// <returns>
    /// The file with all inline array types.
    /// </returns>
    public static GeneratedFile Emit(IEnumerable<FixedArrayShape> shapes, string ns, string header)
    {
        var sb = new StringBuilder(header);
        sb.Append(CultureInfo.InvariantCulture, $"""

            using System.Diagnostics.CodeAnalysis;
            using System.Runtime.CompilerServices;

            namespace {ns};

            """);

        foreach (FixedArrayShape shape in shapes.OrderBy(s => s.Kind).ThenBy(s => s.Rows).ThenBy(s => s.Columns))
        {
            sb.Append('\n');
            sb.Append(shape.Kind switch
            {
                FixedArrayKind.Array2D => Array2D(shape),
                FixedArrayKind.Utf8String => Utf8String(shape),
                _ => Array(shape),
            });
        }

        return new GeneratedFile(FileName, sb.ToString().ReplaceLineEndings("\n"));
    }

    #region Implementation
    private static string Array(FixedArrayShape shape) => $$"""
        /// <summary>A C array <c>T[{{shape.Rows}}]</c>, stored inline. Index it like an array or convert it to <see cref="System.Span{T}"/>.</summary>
        [InlineArray({{shape.Rows}})]
        public struct {{shape.TypeName}}<T>
            where T : unmanaged
        {
            public const int Length = {{shape.Rows}};

            private T _element0;
        }

        """;

    private static string Array2D(FixedArrayShape shape) => $$"""
        /// <summary>
        /// A C array <c>T[{{shape.Rows}}][{{shape.Columns}}]</c>, stored inline in row-major order. Index it with <c>[row, column]</c>,
        /// or as a flat array of <see cref="Length"/> elements.
        /// </summary>
        [InlineArray({{shape.Rows * shape.Columns}})]
        public struct {{shape.TypeName}}<T>
            where T : unmanaged
        {
            public const int Rows = {{shape.Rows}};
            public const int Columns = {{shape.Columns}};
            public const int Length = Rows * Columns;

            private T _element0;

            [UnscopedRef]
            public ref T this[int row, int column]
            {
                get
                {
                    if ((uint)row >= Rows || (uint)column >= Columns)
                    {
                        throw new System.IndexOutOfRangeException();
                    }

                    return ref Unsafe.Add(ref _element0, (row * Columns) + column);
                }
            }
        }

        """;

    private static string Utf8String(FixedArrayShape shape) => $$"""
        /// <summary>A C string <c>char[{{shape.Rows}}]</c>, stored inline as null-terminated UTF-8.</summary>
        [InlineArray({{shape.Rows}})]
        public struct {{shape.TypeName}}
        {
            public const int Length = {{shape.Rows}};

            private byte _element0;

            /// <summary>The text up to the first null character, as UTF-8.</summary>
            [UnscopedRef]
            public readonly System.ReadOnlySpan<byte> AsSpan()
            {
                System.ReadOnlySpan<byte> text = this;
                int length = System.MemoryExtensions.IndexOf(text, (byte)0);
                return length < 0 ? text : text[..length];
            }

            /// <summary>The text up to the first null character.</summary>
            public override readonly string ToString() => System.Text.Encoding.UTF8.GetString(AsSpan());
        }

        """;
    #endregion
}
