// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// Adds the FlagBits enums that C does not have, so that every flags type can be typed (see the remaps in ClangSharpRunner):
/// <list type="bullet">
/// <item>
/// 64-bit flags: C declares their bits as constants (<c>static const VkAccessFlagBits2 VK_ACCESS_2_SHADER_READ_BIT</c>),
/// which ClangSharp puts into <c>Vk</c>. They become <c>enum VkAccessFlagBits2 : ulong</c>; <see cref="RenamePlan"/> drops the constants.
/// </item>
/// <item>
/// Reserved flags without any bits yet, e.g. <c>VkPipelineDynamicStateCreateFlags</c>: an empty enum, which gets <c>None</c> later.
/// </item>
/// </list>
/// The enums use the C names, so they are renamed like everything else.
/// </summary>
internal static class FlagsSynthesizer
{
    /// <summary>
    /// Creates the missing FlagBits enums.
    /// </summary>
    /// <param name="clangSharpOutput">
    /// The ClangSharp output.
    /// </param>
    /// <param name="ns">
    /// Namespace of the bindings.
    /// </param>
    /// <param name="registry">
    /// The flags types of vk.xml.
    /// </param>
    /// <param name="header">
    /// The first lines of every generated file.
    /// </param>
    /// <returns>
    /// One file per added enum.
    /// </returns>
    public static List<GeneratedFile> Create(Compilation clangSharpOutput, string ns, Registry registry, string header)
    {
        INamespaceSymbol target = clangSharpOutput.GlobalNamespace.FindNamespace(ns)
            ?? throw new GeneratorException($"Namespace {ns} not found in the ClangSharp output.");

        var existing = target.GetTypeMembers()
            .Where(t => t.TypeKind == TypeKind.Enum)
            .Select(t => t.Name)
            .ToHashSet(StringComparer.Ordinal);

        ILookup<string, IFieldSymbol> constants = (target.GetTypeMembers(RenamePlan.ConstantsClass).FirstOrDefault()?.GetMembers() ?? [])
            .OfType<IFieldSymbol>()
            .Select(f => (Field: f, Type: RenamePlan.FlagBitsConstantType(f)))
            .Where(c => c.Type is not null)
            .ToLookup(c => c.Type!, c => c.Field, StringComparer.Ordinal);

        var files = new List<GeneratedFile>();

        foreach (Bitmask bitmask in registry.Bitmasks.DistinctBy(b => b.FlagBits).OrderBy(b => b.FlagBits, StringComparer.Ordinal))
        {
            if (existing.Contains(bitmask.FlagBits))
            {
                continue;
            }

            var sb = new StringBuilder(header);

            sb.Append('\n');
            sb.Append(CultureInfo.InvariantCulture, $"namespace {ns};\n\n");
            sb.Append(CultureInfo.InvariantCulture, $"public enum {bitmask.FlagBits} : {(bitmask.Is64Bit ? "ulong" : "uint")}\n{{\n");

            foreach (IFieldSymbol constant in constants[bitmask.FlagBits])
            {
                string value = (constant.DeclaringSyntaxReferences[0].GetSyntax() as VariableDeclaratorSyntax)?.Initializer?.Value.ToString()
                    ?? throw new GeneratorException($"{constant.Name} has no value.");
                sb.Append(CultureInfo.InvariantCulture, $"    {constant.Name} = {value},\n");
            }

            sb.Append("}\n");
            files.Add(new GeneratedFile(bitmask.FlagBits + ".cs", sb.ToString()));
        }

        return files;
    }
}
