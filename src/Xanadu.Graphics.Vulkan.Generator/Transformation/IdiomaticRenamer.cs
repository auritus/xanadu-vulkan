// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// Applies a <see cref="RenamePlan"/> to the ClangSharp output: declarations and all references, via the semantic model.
/// </summary>
internal static partial class IdiomaticRenamer
{
    /// <summary>
    /// Rewrites the files of a compilation.
    /// </summary>
    /// <param name="compilation">
    /// The ClangSharp output the plan was created from.
    /// </param>
    /// <param name="plan">
    /// The renames, removals and additions.
    /// </param>
    /// <returns>
    /// The rewritten files. A file named after a renamed type gets the new type name.
    /// </returns>
    public static List<GeneratedFile> Apply(CSharpCompilation compilation, RenamePlan plan)
    {
        var files = new List<GeneratedFile>();
        foreach (SyntaxTree tree in compilation.SyntaxTrees)
        {
            var root = new Rewriter(compilation.GetSemanticModel(tree), plan).Visit(tree.GetRoot())!;
            var name = Path.GetFileNameWithoutExtension(tree.FilePath);
            var fileName = (plan.TypeNames.TryGetValue(name, out string? renamed) ? renamed : name) + ".cs";

            files.Add(new GeneratedFile(fileName, root.ToFullString()));
        }

        return files;
    }

    #region Implementation
    // ClangSharp writes LF line endings.
    private const string Eol = "\n";
    #endregion
}
