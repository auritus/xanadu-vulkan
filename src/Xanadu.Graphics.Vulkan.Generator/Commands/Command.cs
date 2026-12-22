// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator.Commands;

/// <summary>
/// A command of the function table.
/// </summary>
/// <param name="Name">
/// Native command name, e.g. <c>vkCreateInstance</c>.
/// </param>
/// <param name="FieldType">
/// Function pointer type of the <c>_vkXxx</c> field.
/// </param>
/// <param name="ReturnType">
/// C# return type.
/// </param>
/// <param name="Params">
/// The parameters in declaration order.
/// </param>
internal sealed record Command(string Name, string FieldType, string ReturnType, IReadOnlyList<Param> Params);
