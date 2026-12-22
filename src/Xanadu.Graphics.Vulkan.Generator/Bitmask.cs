// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator;

/// <summary>
/// A flags type such as <c>VkAccessFlags</c>, which C declares as plain <c>VkFlags</c>/<c>VkFlags64</c>.
/// </summary>
/// <param name="Name">
/// Flags type, e.g. <c>VkAccessFlags</c> or the alias <c>VkAccessFlags2KHR</c>.
/// </param>
/// <param name="FlagBits">
/// Enum of its bits, e.g. <c>VkAccessFlagBits</c>. Flags without bits yet get the name they will have, e.g.
/// <c>VkPipelineDynamicStateCreateFlagBits</c>.
/// </param>
/// <param name="Is64Bit">
/// Based on <c>VkFlags64</c>; its bits are constants in C, not an enum.
/// </param>
internal sealed record Bitmask(string Name, string FlagBits, bool Is64Bit);
