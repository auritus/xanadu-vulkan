// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// A scale, rotation and translation transform of a motion instance, <c>VkSRTDataNV</c>.
/// </summary>
public partial struct SRTDataNv
{
    /// <summary>
    /// Gets or sets the rotation quaternion.
    /// </summary>
    /// <value>
    /// <see cref="Qx"/>, <see cref="Qy"/>, <see cref="Qz"/> and <see cref="Qw"/> as a quaternion.
    /// </value>
    public Quaternion Rotation
    {
        readonly get => new(Qx, Qy, Qz, Qw);
        set
        {
            Qx = value.X;
            Qy = value.Y;
            Qz = value.Z;
            Qw = value.W;
        }
    }

    /// <summary>
    /// Gets or sets the translation applied after the rotation.
    /// </summary>
    /// <value>
    /// <see cref="Tx"/>, <see cref="Ty"/> and <see cref="Tz"/> as a vector.
    /// </value>
    public Vector3 Translation
    {
        readonly get => new(Tx, Ty, Tz);
        set
        {
            Tx = value.X;
            Ty = value.Y;
            Tz = value.Z;
        }
    }
}
