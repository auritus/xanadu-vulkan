// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Generator.Commands;

/// <summary>
/// What a command parameter points to; decides which overloads it gets.
/// </summary>
internal enum PointeeKind
{
    NotPointer,
    Void,
    Primitive,
    Enum,
    Struct,
    StructWithSType,
    Pointer,
    Other,
}
