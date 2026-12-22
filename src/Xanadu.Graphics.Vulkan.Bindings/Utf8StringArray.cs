// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Runtime.InteropServices;
using System.Text;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// Represents an immutable array of null-terminated UTF-8 strings in native memory, as Vulkan expects for the
/// <c>const char* const*</c> fields <see cref="InstanceCreateInfo.PpEnabledLayerNames"/>,
/// <see cref="InstanceCreateInfo.PpEnabledExtensionNames"/>, <see cref="DeviceCreateInfo.PpEnabledLayerNames"/>
/// and <see cref="DeviceCreateInfo.PpEnabledExtensionNames"/>.
/// </summary>
/// <remarks>
/// The pointers and the strings live in one block of native memory, which stays valid until the array is disposed.
/// Keep the array alive for as long as Vulkan reads it, usually the create call:
/// <code>
/// using var layers = new Utf8StringArray("VK_LAYER_KHRONOS_validation");
///
/// var createInfo = new InstanceCreateInfo
/// {
///     EnabledLayerCount = layers.Count,
///     PpEnabledLayerNames = layers.Pointer,
/// };
/// </code>
/// </remarks>
public sealed unsafe class Utf8StringArray : IDisposable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Utf8StringArray"/> class with the given strings.
    /// </summary>
    /// <param name="values">
    /// The strings to copy into native memory.
    /// </param>
    /// <exception cref="ArgumentException">
    /// A value is <see langword="null"/> or contains a null character.
    /// </exception>
    public Utf8StringArray(params ReadOnlySpan<string> values)
    {
        _count = values.Length;

        if (_count == 0)
        {
            return;
        }

        // [pointer 0 .. pointer n-1][string 0\0][string 1\0]...
        var size = (nuint)(_count * sizeof(sbyte*));

        foreach (string value in values)
        {
            if (value is null || value.Contains('\0', StringComparison.Ordinal))
            {
                throw new ArgumentException("Every value must be non-null and free of null characters.", nameof(values));
            }

            size += (nuint)Encoding.UTF8.GetByteCount(value) + 1;
        }

        _pointers = (sbyte**)NativeMemory.Alloc(size);

        var text = (byte*)(_pointers + _count);
        var end = (byte*)_pointers + size;

        for (var i = 0; i < _count; i++)
        {
            var length = Encoding.UTF8.GetBytes(values[i], new Span<byte>(text, (int)(end - text)));

            text[length] = 0;
            _pointers[i] = (sbyte*)text;

            text += length + 1;
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Utf8StringArray"/> class with the strings of a sequence.
    /// </summary>
    /// <param name="values">
    /// The strings to copy into native memory. The sequence is enumerated once.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="values"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A value is <see langword="null"/> or contains a null character.
    /// </exception>
    public Utf8StringArray(IEnumerable<string> values)
        : this([.. values ?? throw new ArgumentNullException(nameof(values))])
    {
    }

    /// <summary>
    /// Gets the number of strings, typed for count fields such as <see cref="InstanceCreateInfo.EnabledLayerCount"/>.
    /// </summary>
    public uint Count => (uint)_count;

    /// <summary>
    /// Gets the array of string pointers.
    /// </summary>
    /// <value>
    /// The first pointer, or <see langword="null"/> when the array is empty, which Vulkan accepts together with a
    /// count of 0.
    /// </value>
    /// <exception cref="ObjectDisposedException">
    /// The array was disposed.
    /// </exception>
    public sbyte** Pointer
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            return _pointers;
        }
    }

    /// <summary>
    /// Gets a string of the array, decoded from UTF-8.
    /// </summary>
    /// <param name="index">
    /// The zero-based index of the string.
    /// </param>
    /// <returns>
    /// The string at <paramref name="index"/>.
    /// </returns>
    /// <exception cref="ObjectDisposedException">
    /// The array was disposed.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="index"/> is negative or not less than <see cref="Count"/>.
    /// </exception>
    public string this[int index]
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)index, (uint)_count, nameof(index));

            return Marshal.PtrToStringUTF8((nint)_pointers[index])!;
        }
    }

    /// <summary>
    /// Frees the native memory. <see cref="Pointer"/> and the strings it points to become invalid.
    /// </summary>
    public void Dispose()
    {
        Free();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Frees the native memory if the array was not disposed.
    /// </summary>
    ~Utf8StringArray()
    {
        Free();
    }

    #region Implementation
    private readonly int _count;
    private sbyte** _pointers;
    private bool _disposed;

    private void Free()
    {
        if (_disposed)
        {
            return;
        }

        NativeMemory.Free(_pointers);
        _pointers = null;
        _disposed = true;
    }
    #endregion
}
