// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Runtime.InteropServices;

namespace Xanadu.Graphics.Vulkan.Bindings.Tests;

public unsafe class Utf8StringArrayTests
{
    [Fact]
    public void Constructor_WritesNullTerminatedUtf8Strings()
    {
        using var array = new Utf8StringArray("VK_LAYER_KHRONOS_validation", "Grüße");

        Assert.Equal(2u, array.Count);
        Assert.Equal("VK_LAYER_KHRONOS_validation", Marshal.PtrToStringUTF8((nint)array.Pointer[0]));
        Assert.Equal("Grüße", Marshal.PtrToStringUTF8((nint)array.Pointer[1]));
        Assert.Equal("Grüße", array[1]);
    }

    [Fact]
    public void Constructor_TakesArraysCollectionsAndSequences()
    {
        string[] array = ["a", "b"];
        List<string> list = ["c"];

        using var fromArray = new Utf8StringArray(array);
        using var fromCollectionExpression = new Utf8StringArray(["d", "e", "f"]);
        using var fromList = new Utf8StringArray(list);
        using var fromQuery = new Utf8StringArray(Enumerable.Range(0, 100).Select(i => $"layer{i}"));

        Assert.Equal(2u, fromArray.Count);
        Assert.Equal(3u, fromCollectionExpression.Count);
        Assert.Equal("c", fromList[0]);
        Assert.Equal("layer99", fromQuery[99]);
    }

    [Fact]
    public void Empty_HasNullPointer()
    {
        using var array = new Utf8StringArray();

        Assert.Equal(0u, array.Count);
        Assert.True(array.Pointer == null);
    }

    [Fact]
    public void Constructor_RejectsNullAndEmbeddedNull()
    {
        Assert.Throws<ArgumentException>(() => new Utf8StringArray("a\0b"));
        Assert.Throws<ArgumentException>(() => new Utf8StringArray(new string[] { null! }));
        Assert.Throws<ArgumentNullException>(() => new Utf8StringArray((IEnumerable<string>)null!));
    }

    [Fact]
    public void Indexer_ChecksBounds()
    {
        using var array = new Utf8StringArray("x");

        Assert.Throws<ArgumentOutOfRangeException>(() => array[1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => array[-1]);
    }

    [Fact]
    public void Dispose_InvalidatesArray()
    {
        var array = new Utf8StringArray("x");

        array.Dispose();
        array.Dispose();

        Assert.Throws<ObjectDisposedException>(() => (nint)array.Pointer);
        Assert.Throws<ObjectDisposedException>(() => array[0]);
    }
}
