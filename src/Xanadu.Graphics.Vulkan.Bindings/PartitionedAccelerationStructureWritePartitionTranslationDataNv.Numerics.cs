// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// The translation of a partition in a partitioned acceleration structure,
/// <c>VkPartitionedAccelerationStructureWritePartitionTranslationDataNV</c>.
/// </summary>
public partial struct PartitionedAccelerationStructureWritePartitionTranslationDataNv
{
    /// <summary>
    /// Gets or sets <see cref="PartitionTranslation"/> as a <see cref="Vector3"/>: the translation applied to the
    /// instances of the partition.
    /// </summary>
    /// <value>
    /// The three elements of <see cref="PartitionTranslation"/> as X, Y and Z.
    /// </value>
    public Vector3 PartitionTranslationVector
    {
        readonly get => Unsafe.BitCast<FixedArray3<float>, Vector3>(PartitionTranslation);
        set => PartitionTranslation = Unsafe.BitCast<Vector3, FixedArray3<float>>(value);
    }
}
