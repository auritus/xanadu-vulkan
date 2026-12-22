// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// Provides the function-like version macros of <c>vulkan_core.h</c>, which ClangSharp does not translate.
/// </summary>
public static partial class Vk
{
    /// <summary>
    /// Packs a Vulkan API version, like <c>VK_MAKE_API_VERSION</c>.
    /// </summary>
    /// <param name="variant">
    /// The variant, 3 bits.
    /// </param>
    /// <param name="major">
    /// The major version, 7 bits.
    /// </param>
    /// <param name="minor">
    /// The minor version, 10 bits.
    /// </param>
    /// <param name="patch">
    /// The patch version, 12 bits.
    /// </param>
    /// <returns>
    /// The packed version.
    /// </returns>
    public static uint MakeApiVersion(uint variant, uint major, uint minor, uint patch) =>
        (variant << 29) | (major << 22) | (minor << 12) | patch;

    /// <summary>
    /// Gets the variant of a packed API version, like <c>VK_API_VERSION_VARIANT</c>.
    /// </summary>
    /// <param name="version">
    /// The packed version.
    /// </param>
    /// <returns>
    /// The variant.
    /// </returns>
    public static uint ApiVersionVariant(uint version) => version >> 29;

    /// <summary>
    /// Gets the major version of a packed API version, like <c>VK_API_VERSION_MAJOR</c>.
    /// </summary>
    /// <param name="version">
    /// The packed version.
    /// </param>
    /// <returns>
    /// The major version.
    /// </returns>
    public static uint ApiVersionMajor(uint version) => (version >> 22) & 0x7Fu;

    /// <summary>
    /// Gets the minor version of a packed API version, like <c>VK_API_VERSION_MINOR</c>.
    /// </summary>
    /// <param name="version">
    /// The packed version.
    /// </param>
    /// <returns>
    /// The minor version.
    /// </returns>
    public static uint ApiVersionMinor(uint version) => (version >> 12) & 0x3FFu;

    /// <summary>
    /// Gets the patch version of a packed API version, like <c>VK_API_VERSION_PATCH</c>.
    /// </summary>
    /// <param name="version">
    /// The packed version.
    /// </param>
    /// <returns>
    /// The patch version.
    /// </returns>
    public static uint ApiVersionPatch(uint version) => version & 0xFFFu;

    /// <summary>
    /// Packs a video codec standard version, like <c>VK_MAKE_VIDEO_STD_VERSION</c>.
    /// </summary>
    /// <param name="major">
    /// The major version, 10 bits.
    /// </param>
    /// <param name="minor">
    /// The minor version, 10 bits.
    /// </param>
    /// <param name="patch">
    /// The patch version, 12 bits.
    /// </param>
    /// <returns>
    /// The packed version.
    /// </returns>
    public static uint MakeVideoStdVersion(uint major, uint minor, uint patch) =>
        (major << 22) | (minor << 12) | patch;
}
