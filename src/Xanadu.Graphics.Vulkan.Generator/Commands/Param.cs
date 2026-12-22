// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator.Commands;

/// <summary>
/// A parameter of a command, as C# sees it.
/// </summary>
/// <param name="Type">
/// C# parameter type.
/// </param>
/// <param name="PointeeType">
/// Pointee type when <paramref name="Type"/> is a pointer, else null.
/// </param>
/// <param name="Kind">
/// What the pointer points to.
/// </param>
internal sealed record Param(string Type, string? PointeeType, PointeeKind Kind);
