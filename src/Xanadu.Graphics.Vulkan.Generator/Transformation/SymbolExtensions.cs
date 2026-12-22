// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Microsoft.CodeAnalysis;

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// Helpers for Roslyn symbols.
/// </summary>
internal static class SymbolExtensions
{
    /// <summary>
    /// Finds a namespace by its dotted name.
    /// </summary>
    /// <param name="global">
    /// The global namespace of a compilation.
    /// </param>
    /// <param name="ns">
    /// The dotted name, e.g. <c>Xanadu.Graphics.Vulkan</c>.
    /// </param>
    /// <returns>
    /// The namespace with the dotted name <paramref name="ns"/> below <paramref name="global"/>, or null.
    /// </returns>
    public static INamespaceSymbol? FindNamespace(this INamespaceSymbol global, string ns)
    {
        INamespaceSymbol? current = global;

        foreach (string part in ns.Split('.'))
        {
            current = current?.GetNamespaceMembers().FirstOrDefault(n => n.Name == part);
        }

        return current;
    }
}
