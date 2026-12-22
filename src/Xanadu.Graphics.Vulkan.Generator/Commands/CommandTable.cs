// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator.Commands;

/// <summary>
/// The function table as read from the bindings: one entry per private <c>_vk*</c> field of <c>VkCommands</c>.
/// </summary>
/// <param name="Namespace">
/// Namespace of <c>VkCommands</c>.
/// </param>
/// <param name="Commands">
/// The commands in field order.
/// </param>
internal sealed record CommandTable(string Namespace, IReadOnlyList<Command> Commands);
