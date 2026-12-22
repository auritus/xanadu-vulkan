// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Xanadu.Graphics.Vulkan.Generator;

/// <summary>
/// Roslyn compilations of the bindings, referencing the framework the generator runs on.
/// </summary>
internal static class Compiler
{
    /// <summary>
    /// Parses C# source with the language version of the bindings.
    /// </summary>
    /// <param name="text">
    /// The source.
    /// </param>
    /// <param name="path">
    /// The file name, for diagnostics.
    /// </param>
    /// <returns>
    /// The syntax tree.
    /// </returns>
    public static SyntaxTree Parse(string text, string path) => CSharpSyntaxTree.ParseText(text, s_parseOptions, path);

    /// <summary>
    /// Creates a compilation of syntax trees.
    /// </summary>
    /// <param name="trees">
    /// The syntax trees.
    /// </param>
    /// <returns>
    /// A compilation of <paramref name="trees"/>; <see cref="CSharpCompilation.SyntaxTrees"/> holds only those.
    /// </returns>
    public static CSharpCompilation Create(IEnumerable<SyntaxTree> trees) =>
        CSharpCompilation.Create(
            "Xanadu.Graphics.Vulkan.Generated",
            trees,
            s_references.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable));

    /// <summary>
    /// Creates a compilation of files as the bindings project builds them, with implicit usings.
    /// </summary>
    /// <param name="files">
    /// The files.
    /// </param>
    /// <returns>
    /// A compilation of <paramref name="files"/>.
    /// </returns>
    public static CSharpCompilation Create(IEnumerable<GeneratedFile> files) =>
        Create(files.Select(f => Parse(f.Content, f.FileName)).Append(s_implicitUsings));

    /// <summary>
    /// Compiles files and throws when they do not compile.
    /// </summary>
    /// <param name="files">
    /// The files.
    /// </param>
    /// <exception cref="GeneratorException">
    /// The files do not compile; the message lists the first errors.
    /// </exception>
    public static void Verify(IEnumerable<GeneratedFile> files)
    {
        Diagnostic[] errors = [.. Create(files).GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)];
        if (errors.Length > 0)
        {
            throw new GeneratorException(
                $"The bindings do not compile ({errors.Length} errors):{Environment.NewLine}" +
                string.Join(Environment.NewLine, errors.Take(20).Select(e => "  " + e)));
        }
    }

    #region Implementation
    private static readonly CSharpParseOptions s_parseOptions = new(LanguageVersion.Preview);

    private static readonly Lazy<MetadataReference[]> s_references = new(() =>
        [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p))]);

    // The SDK's implicit usings (ImplicitUsings=enable in Directory.Build.props), which hand-written files rely on.
    private static readonly SyntaxTree s_implicitUsings = Parse("""
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """, "ImplicitUsings.cs");
    #endregion
}
