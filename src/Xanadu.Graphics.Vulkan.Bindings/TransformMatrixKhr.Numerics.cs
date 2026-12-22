// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// A 3x4 row-major affine transform that transforms column vectors, <c>VkTransformMatrixKHR</c>.
/// </summary>
public partial struct TransformMatrixKhr
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TransformMatrixKhr"/> struct from a <see cref="Matrix4x4"/>.
    /// </summary>
    /// <param name="matrix">
    /// An affine transform in the <see cref="System.Numerics"/> convention (row vectors, translation in
    /// <see cref="Matrix4x4.M41"/> to <see cref="Matrix4x4.M43"/>).
    /// </param>
    /// <remarks>
    /// Vulkan stores a 3x4 matrix that transforms column vectors, so the matrix is transposed:
    /// <c>Matrix[row, column]</c> is element <c>[column + 1, row + 1]</c> of <paramref name="matrix"/>. The fourth
    /// column of <paramref name="matrix"/> (<see cref="Matrix4x4.M14"/> to <see cref="Matrix4x4.M44"/>) has no place
    /// in Vulkan and is ignored.
    /// </remarks>
    public TransformMatrixKhr(Matrix4x4 matrix)
    {
        for (int row = 0; row < FixedArray3x4<float>.Rows; row++)
        {
            for (int column = 0; column < FixedArray3x4<float>.Columns; column++)
            {
                Matrix[row, column] = matrix[column, row];
            }
        }
    }

    /// <summary>
    /// Converts this instance to a <see cref="Matrix4x4"/>.
    /// </summary>
    /// <returns>
    /// The transposed matrix in the <see cref="System.Numerics"/> convention, with 0, 0, 0, 1 as fourth column.
    /// </returns>
    public readonly Matrix4x4 ToMatrix4x4()
    {
        Matrix4x4 result = Matrix4x4.Identity;

        for (int row = 0; row < FixedArray3x4<float>.Rows; row++)
        {
            for (int column = 0; column < FixedArray3x4<float>.Columns; column++)
            {
                result[column, row] = Matrix[row, column];
            }
        }

        return result;
    }
}
