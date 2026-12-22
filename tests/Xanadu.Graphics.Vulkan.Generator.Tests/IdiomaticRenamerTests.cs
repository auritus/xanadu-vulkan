// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Xanadu.Graphics.Vulkan.Generator.Naming;
using Xanadu.Graphics.Vulkan.Generator.Transformation;

namespace Xanadu.Graphics.Vulkan.Generator.Tests;

/// <summary>
/// Flag synthesis and renaming of a miniature ClangSharp output: declarations, references, drops, additions, file names.
/// </summary>
public class IdiomaticRenamerTests
{
    [Fact]
    public void RenamesTypesConstructorsAndMessages()
    {
        string buffer = Rename().Files["Buffer.cs"];

        Assert.Contains("public readonly partial struct Buffer : IEquatable<Buffer>", buffer, StringComparison.Ordinal);
        Assert.Contains("public Buffer(nint value)", buffer, StringComparison.Ordinal);
        Assert.Contains("\"obj is not an instance of Buffer.\"", buffer, StringComparison.Ordinal);
    }

    [Fact]
    public void Handles_KeepOnlyExplicitNintConversionsAndNoOrder()
    {
        string buffer = Rename().Files["Buffer.cs"];

        Assert.Contains("public static explicit operator Buffer(nint value)", buffer, StringComparison.Ordinal);
        Assert.Contains("public static explicit operator nint(Buffer value)", buffer, StringComparison.Ordinal);
        Assert.DoesNotContain("implicit", buffer, StringComparison.Ordinal);
        Assert.DoesNotContain("(int value)", buffer, StringComparison.Ordinal);
        Assert.DoesNotContain("IComparable", buffer, StringComparison.Ordinal);
        Assert.DoesNotContain("CompareTo", buffer, StringComparison.Ordinal);
        Assert.DoesNotContain("operator <", buffer, StringComparison.Ordinal);
    }

    [Fact]
    public void RenamesEnumMembersAndDropsMaxEnum()
    {
        string result = Rename().Files["Result.cs"];

        Assert.Contains("public enum Result", result, StringComparison.Ordinal);
        Assert.Contains("Success = 0,", result, StringComparison.Ordinal);
        Assert.Contains("ErrorOutOfDateKhr = -1000001004,", result, StringComparison.Ordinal);
        Assert.DoesNotContain("MAX_ENUM", result, StringComparison.Ordinal);
    }

    [Fact]
    public void DropsAliasThatClashesAndRedirectsItsReferences()
    {
        Dictionary<string, string> files = Rename().Files;

        Assert.DoesNotContain("COLORSPACE", files["ColorSpaceKhr.cs"], StringComparison.Ordinal);
        Assert.Contains("SrgbNonlinearKhr = 0,", files["ColorSpaceKhr.cs"], StringComparison.Ordinal);
        Assert.Contains("ColorSpaceKhr Space = ColorSpaceKhr.SrgbNonlinearKhr;", files["Usage.cs"], StringComparison.Ordinal);
    }

    [Fact]
    public void FlagBits_GetFlagsAttributeAndNone()
    {
        string queue = Rename().Files["QueueFlags.cs"];

        Assert.Contains("using System;", queue, StringComparison.Ordinal);
        Assert.Contains("[Flags]\n[NativeTypeName(\"unsigned int\")]\npublic enum QueueFlags : uint", queue, StringComparison.Ordinal);
        Assert.Contains("    None = 0,\n    Graphics = 0x00000001,", queue, StringComparison.Ordinal);
    }

    [Fact]
    public void ReservedFlags_BecomeEnumWithNone()
    {
        string reserved = Rename().Files["ReservedCreateFlags.cs"];

        Assert.Contains("public enum ReservedCreateFlags : uint", reserved, StringComparison.Ordinal);
        Assert.Contains("None = 0,", reserved, StringComparison.Ordinal);
    }

    [Fact]
    public void SixtyFourBitFlags_MoveFromConstantsIntoEnum()
    {
        Dictionary<string, string> files = Rename().Files;

        Assert.Contains("public enum AccessFlags2 : ulong", files["AccessFlags2.cs"], StringComparison.Ordinal);
        Assert.Contains("None = 0UL,", files["AccessFlags2.cs"], StringComparison.Ordinal);
        Assert.Contains("ShaderRead = 0x00000020UL,", files["AccessFlags2.cs"], StringComparison.Ordinal);
        Assert.Contains("NoneKhr = 0UL,", files["AccessFlags2.cs"], StringComparison.Ordinal);
        Assert.DoesNotContain("ACCESS_2", files["Vk.cs"], StringComparison.Ordinal);
    }

    [Fact]
    public void RenamesStructMembersButNotClangSharpHelpers()
    {
        string info = Rename().Files["BufferCreateInfo.cs"];

        Assert.Contains("public StructureType SType;", info, StringComparison.Ordinal);
        Assert.Contains("public void* PNext;", info, StringComparison.Ordinal);
        Assert.Contains("public Buffer* PBuffer;", info, StringComparison.Ordinal);
        Assert.Contains("public QueueFlags QueueFlags;", info, StringComparison.Ordinal);
        Assert.Contains("public uint _bitfield1;", info, StringComparison.Ordinal);
        Assert.Contains("public uint QueueFamilyIndex", info, StringComparison.Ordinal);
    }

    [Fact]
    public void StructWithSType_GetsConstructorSettingIt()
    {
        string info = Rename().Files["BufferCreateInfo.cs"];

        Assert.Contains("public BufferCreateInfo()\n    {\n        SType = StructureType.BufferCreateInfo;\n    }", info, StringComparison.Ordinal);
    }

    [Fact]
    public void ArrayFields_UseSharedFixedArrays()
    {
        string info = Rename().Files["BufferCreateInfo.cs"];

        Assert.Contains("public FixedUtf8String4 Name;", info, StringComparison.Ordinal);
        Assert.Contains("public FixedArray4<byte> Uuid;", info, StringComparison.Ordinal);
        Assert.Contains("public FixedArray3x2<sbyte> Weights;", info, StringComparison.Ordinal);
        Assert.Contains("public FixedArray2<Buffer> Buffers;", info, StringComparison.Ordinal);
        Assert.Contains("[NativeTypeName(\"int8_t[3][2]\")]", info, StringComparison.Ordinal);
        Assert.DoesNotContain("_e__FixedBuffer", info, StringComparison.Ordinal);
    }

    [Fact]
    public void FixedArrays_AreEmittedOncePerShape()
    {
        (RenamePlan plan, Dictionary<string, string> files) = Rename();
        string arrays = files[FixedArrayEmitter.FileName];

        Assert.Equal(["FixedArray2", "FixedArray4", "FixedArray3x2", "FixedUtf8String4"], plan.FixedArrays.OrderBy(s => s.Kind).ThenBy(s => s.Rows).Select(s => s.TypeName));
        Assert.Contains("[InlineArray(6)]\npublic struct FixedArray3x2<T>", arrays, StringComparison.Ordinal);
        Assert.Contains("public ref T this[int row, int column]", arrays, StringComparison.Ordinal);
        Assert.Contains("public struct FixedUtf8String4\n{", arrays, StringComparison.Ordinal);
        Assert.Contains("public override readonly string ToString()", arrays, StringComparison.Ordinal);
    }

    [Fact]
    public void RenamesConstantsAndDropsPreprocessorMacros()
    {
        string vk = Rename().Files["Vk.cs"];

        Assert.Contains("public const uint MaxExtensionNameSize = 256U;", vk, StringComparison.Ordinal);
        // VK_KHR_MAINTENANCE_1_* and the old VK_KHR_MAINTENANCE1_* get the same name and value: one is kept.
        Assert.Equal(2, vk.Split("KhrMaintenance1ExtensionName").Length);
        Assert.DoesNotContain("VULKAN_CORE_H_", vk, StringComparison.Ordinal);
        Assert.DoesNotContain("VK_VERSION_1_0", vk, StringComparison.Ordinal);
        Assert.DoesNotContain("KhrSurface", vk, StringComparison.Ordinal);
    }

    [Fact]
    public void TurnsCommandTableIntoSealedClassWithPrefixedFields()
    {
        string commands = Rename().Files["VkCommands.cs"];

        Assert.Contains("public sealed unsafe partial class VkCommands", commands, StringComparison.Ordinal);
        Assert.Contains("delegate* unmanaged<Buffer, Result> _vkDoThing;", commands, StringComparison.Ordinal);
    }

    [Fact]
    public void LayoutTests_AreRenamedLikeTheBindings()
    {
        RenamePlan plan = Rename().Plan;
        GeneratedFile test = new("VkBufferCreateInfoTests.cs", """
            namespace Test.Vulkan.UnitTests;

            /// <summary>
            /// Provides validation of the <see cref="VkBufferCreateInfo" /> struct.
            /// </summary>
            public static unsafe partial class VkBufferCreateInfoTests
            {
                public static int Size() => sizeof(VkBufferCreateInfo);
            }
            """);

        GeneratedFile renamed = LayoutTestRenamer.Apply([test], plan, Namespace, "Test.Vulkan.Bindings.Tests").Single();

        Assert.Equal("BufferCreateInfoTests.cs", renamed.FileName);
        Assert.Contains("namespace Test.Vulkan.Bindings.Tests;", renamed.Content, StringComparison.Ordinal);
        Assert.Contains("class BufferCreateInfoTests", renamed.Content, StringComparison.Ordinal);
        Assert.Contains("sizeof(BufferCreateInfo)", renamed.Content, StringComparison.Ordinal);
        Assert.Contains("<see cref=\"BufferCreateInfo\" />", renamed.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void LayoutTests_CorrectKnownWrongSizes()
    {
        RenamePlan plan = Rename().Plan;
        GeneratedFile test = new("StdVideoEncodeH265WeightTableTests.cs", "Assert.Equal(194, sizeof(StdVideoEncodeH265WeightTable));");

        GeneratedFile corrected = LayoutTestRenamer.Apply([test], plan, Namespace, "Test.Vulkan.Bindings.Tests").Single();

        Assert.StartsWith("Assert.Equal(190, sizeof(StdVideoEncodeH265WeightTable));", corrected.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void LayoutTests_FailWhenCorrectionIsStale()
    {
        RenamePlan plan = Rename().Plan;
        GeneratedFile test = new("StdVideoEncodeH265WeightTableTests.cs", "Assert.Equal(190, sizeof(StdVideoEncodeH265WeightTable));");

        Assert.Throws<GeneratorException>(() => LayoutTestRenamer.Apply([test], plan, Namespace, "Test.Vulkan.Bindings.Tests").ToList());
    }

    [Fact]
    public void ReportsClashOfDifferentValues()
    {
        var compilation = Compiler.Create([Compiler.Parse("""
            namespace Test.Vulkan;
            public enum VkFoo { VK_FOO_BAR_2 = 1, VK_FOO_BAR2 = 2 }
            public static partial class Vk { }
            """, "VkFoo.cs")]);

        var plan = RenamePlan.Create(compilation, Namespace, s_naming, s_registry);

        Assert.Single(plan.Errors);
        Assert.Contains("Bar2", plan.Errors[0], StringComparison.Ordinal);
    }

    #region Implementation
    private const string Namespace = "Test.Vulkan";

    private static readonly Registry s_registry = Registry.Parse("""
        <registry>
          <tags><tag name="KHR"/><tag name="EXT"/></tags>
          <types>
            <type category="handle"><type>VK_DEFINE_NON_DISPATCHABLE_HANDLE</type>(<name>VkBuffer</name>)</type>
            <type requires="VkQueueFlagBits" category="bitmask">typedef <type>VkFlags</type> <name>VkQueueFlags</name>;</type>
            <type bitvalues="VkAccessFlagBits2" category="bitmask">typedef <type>VkFlags64</type> <name>VkAccessFlags2</name>;</type>
            <type category="bitmask">typedef <type>VkFlags</type> <name>VkReservedCreateFlags</name>;</type>
            <type category="struct" name="VkBufferCreateInfo">
              <member values="VK_STRUCTURE_TYPE_BUFFER_CREATE_INFO"><type>VkStructureType</type> <name>sType</name></member>
            </type>
          </types>
        </registry>
        """);

    private static readonly VulkanNaming s_naming = new(s_registry.VendorTags);

    // Shaped like ClangSharp's output, one type per file.
    private static readonly Dictionary<string, string> s_clangSharpOutput = new()
    {
        ["VkBuffer.cs"] = """
            using System;

            namespace Test.Vulkan;
            public readonly partial struct VkBuffer : IComparable, IComparable<VkBuffer>, IEquatable<VkBuffer>
            {
                public readonly nint Value;
                public VkBuffer(nint value) { Value = value; }
                public static bool operator <(VkBuffer left, VkBuffer right) => left.Value < right.Value;
                public static bool operator >(VkBuffer left, VkBuffer right) => left.Value > right.Value;
                public static implicit operator VkBuffer(int value) => new VkBuffer(value);
                public static implicit operator VkBuffer(nint value) => new VkBuffer(value);
                public static implicit operator nint(VkBuffer value) => value.Value;
                public int CompareTo(object? obj) => obj is VkBuffer ? 0 : throw new ArgumentException("obj is not an instance of VkBuffer.");
                public int CompareTo(VkBuffer other) => Value.CompareTo(other.Value);
                public bool Equals(VkBuffer other) => Value == other.Value;
                public override bool Equals(object? obj) => obj is VkBuffer other && Equals(other);
                public override int GetHashCode() => Value.GetHashCode();
                public override string ToString() => throw new ArgumentException("obj is not an instance of VkBuffer.");
            }
            """,
        ["VkResult.cs"] = """
            namespace Test.Vulkan;
            public enum VkResult
            {
                VK_SUCCESS = 0,
                VK_ERROR_OUT_OF_DATE_KHR = -1000001004,
                VK_RESULT_MAX_ENUM = 0x7FFFFFFF,
            }
            """,
        ["VkColorSpaceKHR.cs"] = """
            namespace Test.Vulkan;
            public enum VkColorSpaceKHR : uint
            {
                VK_COLORSPACE_SRGB_NONLINEAR_KHR = VK_COLOR_SPACE_SRGB_NONLINEAR_KHR,
                VK_COLOR_SPACE_SRGB_NONLINEAR_KHR = 0,
            }
            """,
        ["VkQueueFlagBits.cs"] = """
            namespace Test.Vulkan;

            [NativeTypeName("unsigned int")]
            public enum VkQueueFlagBits : uint
            {
                VK_QUEUE_GRAPHICS_BIT = 0x00000001,
                VK_QUEUE_FLAG_BITS_MAX_ENUM = 0x7FFFFFFF,
            }
            """,
        ["VkStructureType.cs"] = """
            namespace Test.Vulkan;
            public enum VkStructureType
            {
                VK_STRUCTURE_TYPE_BUFFER_CREATE_INFO = 12,
            }
            """,
        ["VkBufferCreateInfo.cs"] = """
            using System.Runtime.CompilerServices;

            namespace Test.Vulkan;

            public unsafe partial struct VkBufferCreateInfo
            {
                public VkStructureType sType;

                public void* pNext;

                public VkBuffer* pBuffer;

                public VkQueueFlagBits queueFlags;

                [NativeTypeName("char[4]")]
                public _name_e__FixedBuffer name;

                [NativeTypeName("uint8_t[4]")]
                public _uuid_e__FixedBuffer uuid;

                [NativeTypeName("int8_t[3][2]")]
                public _weights_e__FixedBuffer weights;

                [NativeTypeName("VkBuffer[2]")]
                public _buffers_e__FixedBuffer buffers;

                public uint _bitfield1;

                public uint queueFamilyIndex
                {
                    readonly get => _bitfield1 & 0xFFu;
                    set => _bitfield1 = value;
                }

                [InlineArray(4)]
                public partial struct _name_e__FixedBuffer
                {
                    public sbyte e0;
                }

                [InlineArray(4)]
                public partial struct _uuid_e__FixedBuffer
                {
                    public byte e0;
                }

                [InlineArray(3 * 2)]
                public partial struct _weights_e__FixedBuffer
                {
                    public sbyte e0_0;
                }

                public unsafe partial struct _buffers_e__FixedBuffer
                {
                    public VkBuffer e0;
                    public VkBuffer e1;

                    public ref VkBuffer this[int index]
                    {
                        get
                        {
                            fixed (VkBuffer* pThis = &e0)
                            {
                                return ref pThis[index];
                            }
                        }
                    }
                }
            }
            """,
        ["Vk.cs"] = """
            namespace Test.Vulkan;
            public static unsafe partial class Vk
            {
                [NativeTypeName("const VkAccessFlagBits2")]
                public const ulong VK_ACCESS_2_NONE = 0UL;
                [NativeTypeName("const VkAccessFlagBits2")]
                public const ulong VK_ACCESS_2_SHADER_READ_BIT = 0x00000020UL;
                [NativeTypeName("const VkAccessFlagBits2")]
                public const ulong VK_ACCESS_2_NONE_KHR = 0UL;
                public const int VULKAN_CORE_H_ = 1;
                public const int VK_VERSION_1_0 = 1;
                public const int VK_KHR_surface = 1;
                public const uint VK_MAX_EXTENSION_NAME_SIZE = 256U;
                public static System.ReadOnlySpan<byte> VK_KHR_MAINTENANCE_1_EXTENSION_NAME => "VK_KHR_maintenance1"u8;
                public static System.ReadOnlySpan<byte> VK_KHR_MAINTENANCE1_EXTENSION_NAME => "VK_KHR_maintenance1"u8;
            }
            """,
        ["VkCommands.cs"] = """
            namespace Test.Vulkan;
            public static unsafe partial class VkCommands
            {
                private delegate* unmanaged<VkBuffer, VkResult> vkDoThing;
            }
            """,
        ["Usage.cs"] = """
            namespace Test.Vulkan;
            public static class Usage
            {
                public static VkResult Last = VkResult.VK_ERROR_OUT_OF_DATE_KHR;
                public static uint Size = Vk.VK_MAX_EXTENSION_NAME_SIZE;
                public static VkColorSpaceKHR Space = VkColorSpaceKHR.VK_COLORSPACE_SRGB_NONLINEAR_KHR;
            }
            """,
        ["NativeTypeNameAttribute.cs"] = """
            namespace Test.Vulkan;
            [System.AttributeUsage(System.AttributeTargets.All)]
            internal sealed partial class NativeTypeNameAttribute(string name) : System.Attribute
            {
                public string Name { get; } = name;
            }
            """,
    };

    private static (RenamePlan Plan, Dictionary<string, string> Files) Rename()
    {
        // ClangSharp writes LF; this source file may not.
        var compilation = Compiler.Create(s_clangSharpOutput.Select(f => Compiler.Parse(f.Value.ReplaceLineEndings("\n"), f.Key)));
        compilation = compilation.AddSyntaxTrees(
            FlagsSynthesizer.Create(compilation, Namespace, s_registry, "// <auto-generated/>\n").Select(f => Compiler.Parse(f.Content, f.FileName)));
        var plan = RenamePlan.Create(compilation, Namespace, s_naming, s_registry);
        Assert.Empty(plan.Errors);
        List<GeneratedFile> files = IdiomaticRenamer.Apply(compilation, plan);
        files.Add(FixedArrayEmitter.Emit(plan.FixedArrays, Namespace, "// <auto-generated/>\n"));
        Compiler.Verify(files);
        return (plan, files.ToDictionary(f => f.FileName, f => f.Content));
    }
    #endregion
}
