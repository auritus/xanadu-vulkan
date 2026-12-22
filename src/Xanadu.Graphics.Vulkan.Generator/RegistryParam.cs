// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator;

/// <summary>
/// Command parameter metadata from vk.xml.
/// </summary>
/// <param name="Name">
/// Parameter name.
/// </param>
/// <param name="IsConst">
/// Declared as <c>const T*</c>.
/// </param>
/// <param name="PointerDepth">
/// Number of <c>*</c> in the declaration.
/// </param>
/// <param name="IsFixedArray">
/// Declared as <c>T name[N]</c>.
/// </param>
/// <param name="Len">
/// The <c>len</c> attribute, e.g. <c>pPropertyCount</c> or <c>null-terminated</c>.
/// </param>
/// <param name="IsOptional">
/// The pointer itself may be null (first element of <c>optional</c>).
/// </param>
internal sealed record RegistryParam(string Name, bool IsConst, int PointerDepth, bool IsFixedArray, string? Len, bool IsOptional);
