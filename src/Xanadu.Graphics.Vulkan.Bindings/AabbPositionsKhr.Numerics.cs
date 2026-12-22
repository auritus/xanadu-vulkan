// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// An axis-aligned bounding box, <c>VkAabbPositionsKHR</c>.
/// </summary>
public partial struct AabbPositionsKhr
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AabbPositionsKhr"/> struct from two corners.
    /// </summary>
    /// <param name="min">
    /// The minimum corner of the box.
    /// </param>
    /// <param name="max">
    /// The maximum corner of the box.
    /// </param>
    public AabbPositionsKhr(Vector3 min, Vector3 max)
    {
        Min = min;
        Max = max;
    }

    /// <summary>
    /// Gets or sets the minimum corner of the box.
    /// </summary>
    /// <value>
    /// <see cref="MinX"/>, <see cref="MinY"/> and <see cref="MinZ"/> as a vector.
    /// </value>
    public Vector3 Min
    {
        readonly get => new(MinX, MinY, MinZ);
        set
        {
            MinX = value.X;
            MinY = value.Y;
            MinZ = value.Z;
        }
    }

    /// <summary>
    /// Gets or sets the maximum corner of the box.
    /// </summary>
    /// <value>
    /// <see cref="MaxX"/>, <see cref="MaxY"/> and <see cref="MaxZ"/> as a vector.
    /// </value>
    public Vector3 Max
    {
        readonly get => new(MaxX, MaxY, MaxZ);
        set
        {
            MaxX = value.X;
            MaxY = value.Y;
            MaxZ = value.Z;
        }
    }
}
