// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Bindings.Tests;

public unsafe class CoreTests
{
    [Fact]
    public void Bool32_ConvertsToAndFromBool()
    {
        Bool32 yes = true;

        Assert.True(yes);
        Assert.Equal(1u, yes.Value);
        Assert.Equal(Bool32.False, (Bool32)false);
        Assert.Equal(sizeof(uint), sizeof(Bool32));
    }

    [Fact]
    public void MakeApiVersion_MatchesConstants()
    {
        Assert.Equal(Vk.ApiVersion1_3, Vk.MakeApiVersion(0, 1, 3, 0));
        Assert.Equal(1u, Vk.ApiVersionMajor(Vk.HeaderVersionComplete));
        Assert.Equal(4u, Vk.ApiVersionMinor(Vk.HeaderVersionComplete));
        Assert.Equal((uint)Vk.HeaderVersion, Vk.ApiVersionPatch(Vk.HeaderVersionComplete));
    }

    [Fact]
    public void StructConstructor_SetsStructureType()
    {
        var info = new InstanceCreateInfo
        {
            EnabledLayerCount = 0,
        };

        Assert.Equal(StructureType.InstanceCreateInfo, info.SType);
        Assert.Equal(StructureType.ApplicationInfo, new ApplicationInfo().SType);
    }

    [Fact]
    public void StructDefault_DoesNotRunConstructor()
    {
        Assert.Equal(default, default(InstanceCreateInfo).SType);
    }

    [Fact]
    public void CharBuffer_ReadsTextUpToNull()
    {
        var properties = default(PhysicalDeviceProperties);
        "GPU\0garbage"u8.CopyTo(properties.DeviceName);

        Assert.Equal("GPU", properties.DeviceName.ToString());
        Assert.Equal("GPU"u8, properties.DeviceName.AsSpan());
    }

    [Fact]
    public void CharBuffer_WithoutNull_ReturnsWholeBuffer()
    {
        var properties = default(PhysicalDeviceProperties);
        ((Span<byte>)properties.DeviceName).Fill((byte)'x');

        Assert.Equal(FixedUtf8String256.Length, properties.DeviceName.AsSpan().Length);
    }

    [Fact]
    public void FixedArrays_AreSharedAcrossStructs()
    {
        var properties = default(PhysicalDeviceProperties);
        var id = default(PhysicalDeviceIDProperties);
        properties.PipelineCacheUUID[15] = 7;

        // Same shape, same type: assignable between structs.
        id.DeviceUUID = properties.PipelineCacheUUID;

        Assert.Equal(7, id.DeviceUUID[15]);
        Assert.Equal(16, ((Span<byte>)id.DeviceUUID).Length);
        Assert.Equal(sizeof(byte) * 16, sizeof(FixedArray16<byte>));
    }

    [Fact]
    public void FixedArray2D_IndexesRowMajorAndChecksBounds()
    {
        var segmentation = default(StdVideoAV1Segmentation);
        segmentation.FeatureData[2, 3] = 42;

        Assert.Equal(42, segmentation.FeatureData[(2 * FixedArray8x8<short>.Columns) + 3]);
        Assert.Throws<IndexOutOfRangeException>(() => segmentation.FeatureData[0, 8]);
    }

    [Fact]
    public void HandleArrays_AreFixedArraysToo()
    {
        var group = new PhysicalDeviceGroupProperties();
        group.PhysicalDevices[31] = (PhysicalDevice)(nint)5;

        // A constant 32 does not even compile (CS9166); at run time the index is checked.
        int outOfRange = FixedArray32<PhysicalDevice>.Length;

        Assert.Equal((PhysicalDevice)(nint)5, group.PhysicalDevices[31]);
        Assert.Throws<IndexOutOfRangeException>(() => group.PhysicalDevices[outOfRange]);
    }

    [Fact]
    public void FlagBits_AreFlagsEnums()
    {
        Assert.Equal("ShaderRead, ShaderWrite", (AccessFlags.ShaderRead | AccessFlags.ShaderWrite).ToString());
        Assert.Equal(0x20UL, (ulong)AccessFlags2.ShaderRead);
        Assert.Equal(0u, (uint)PipelineDynamicStateCreateFlags.None);
    }

    [Fact]
    public void Handles_CompareByValue()
    {
        var a = (Buffer)(nint)42;

        Assert.Equal((Buffer)(nint)42, a);
        Assert.NotEqual(default, a);
        Assert.Equal(42, (nint)a);
    }
}
