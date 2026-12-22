// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xanadu.Graphics.Vulkan.Generator.Commands;
using Xanadu.Graphics.Vulkan.Generator.Naming;
using Xanadu.Graphics.Vulkan.Generator.Transformation;

namespace Xanadu.Graphics.Vulkan.Generator;

/// <summary>
/// Regenerates the bindings from Vulkan-Headers:
/// <list type="number">
/// <item>
/// ClangSharp turns the C headers into C#, plus layout tests (<see cref="ClangSharpRunner"/>).
/// </item>
/// <item>
/// Flag enums C does not have are added (<see cref="FlagsSynthesizer"/>).
/// </item>
/// <item>
/// Everything is renamed to idiomatic C#, e.g. <c>VkInstanceCreateInfo.sType</c> to <c>InstanceCreateInfo.SType</c>
/// (<see cref="RenamePlan"/>, <see cref="IdiomaticRenamer"/>).
/// </item>
/// <item>
/// <see cref="CommandEmitter"/> adds the command methods and the overloads from vk.xml.
/// </item>
/// <item>
/// Generated and hand-written files must compile together before Generated/ is replaced.
/// </item>
/// </list>
/// </summary>
internal static class GenerationPipeline
{
    /// <summary>
    /// Namespace of the bindings.
    /// </summary>
    public const string Namespace = "Xanadu.Graphics.Vulkan";

    /// <summary>
    /// Regenerates the bindings and the layout tests.
    /// </summary>
    /// <param name="root">
    /// The repository root.
    /// </param>
    /// <exception cref="GeneratorException">
    /// A step failed; the message says which and why.
    /// </exception>
    public static void Run(string root)
    {
        var bindings = Path.Combine(root, "src", "Xanadu.Graphics.Vulkan.Bindings");
        var output = Path.Combine(bindings, "Generated");
        var testOutput = Path.Combine(root, "tests", "Xanadu.Graphics.Vulkan.Bindings.Tests", "Generated");

        var headers = Path.Combine(root, "externals", "Vulkan-Headers");

        RequireHeaders(headers);

        var registry = Registry.Load(Path.Combine(headers, "registry", "vk.xml"));

        Console.WriteLine($"Vulkan-Headers: VK_HEADER_VERSION {HeaderVersion(headers)}");

        var naming = new VulkanNaming(registry.VendorTags);
        var header = File.ReadAllText(Path.Combine(root, "templates", "generated-header.txt"));

        DirectoryInfo raw = Directory.CreateTempSubdirectory("xanadu-vulkan-");

        try
        {
            var rawBindings = raw.CreateSubdirectory("bindings").FullName;
            var rawTests = raw.CreateSubdirectory("tests").FullName;

            Console.WriteLine("Running ClangSharp...");
            ClangSharpRunner.Run(root, Namespace, registry, rawBindings, rawTests, Path.Combine(root, "artifacts", "clangsharp.log"));

            Console.WriteLine("Renaming...");
            CSharpCompilation clangSharpOutput = Compiler.Create(
                trees: Read(rawBindings).Select(f => Compiler.Parse(f.Content, f.FileName)));

            clangSharpOutput = clangSharpOutput.AddSyntaxTrees(
                trees: FlagsSynthesizer
                    .Create(clangSharpOutput, Namespace, registry, header)
                    .Select(f => Compiler.Parse(f.Content, f.FileName)));

            var plan = RenamePlan.Create(clangSharpOutput, Namespace, naming, registry);

            if (plan.Errors.Count > 0)
            {
                throw new GeneratorException("Name clashes:" + Environment.NewLine + string.Join(Environment.NewLine, plan.Errors.Select(e => "  " + e)));
            }

            var files = IdiomaticRenamer.Apply(clangSharpOutput, plan);

            files.Add(FixedArrayEmitter.Emit(plan.FixedArrays, Namespace, header));

            GeneratedFile[] handWritten = [.. EnumerateNonGeneratedFiles(bindings, output)];
            Console.WriteLine("Emitting commands...");

            INamedTypeSymbol table = Compiler
                .Create([.. files, .. handWritten])
                .GetTypeByMetadataName($"{Namespace}.{CommandEmitter.ClassName}")
                    ?? throw new GeneratorException($"{CommandEmitter.ClassName} not found in the ClangSharp output.");

            var emitter = new CommandEmitter(registry, naming, header);

            CommandTable commands = CommandEmitter.ReadTable(table);

            files.AddRange(emitter.Emit(commands));

            foreach (string warning in emitter.Warnings)
            {
                Console.WriteLine("  warning: " + warning);
            }

            Console.WriteLine("Compiling...");
            Compiler.Verify([.. files, .. handWritten]);

            GeneratedFile[] tests = [.. LayoutTestRenamer.Apply(Read(rawTests), plan, Namespace, "Xanadu.Graphics.Vulkan.Bindings.Tests")];
            GeneratedFile.ReplaceAll(output, files);
            GeneratedFile.ReplaceAll(testOutput, tests);
            Console.WriteLine($"Generated {files.Count} files ({commands.Commands.Count} commands) in {output}");
            Console.WriteLine($"Generated {tests.Length} layout test files in {testOutput}");
        }
        finally
        {
            raw.Delete(recursive: true);
        }
    }

    #region Implementation
    // Vulkan-Headers is a git submodule; a fresh clone without --recurse-submodules has an empty folder.
    private static void RequireHeaders(string headers)
    {
        string[] required = [Path.Combine("registry", "vk.xml"), Path.Combine("include", "vulkan", "vulkan_core.h")];

        var missing = required
            .Where(f => !File.Exists(Path.Combine(headers, f)))
            .ToArray();

        if (missing.Length > 0)
        {
            throw new GeneratorException(
                $"Vulkan-Headers is missing or incomplete ({string.Join(", ", missing)} not found in {headers}).{Environment.NewLine}" +
                $"It is a git submodule; fetch it with:{Environment.NewLine}" +
                "  git submodule update --init externals/Vulkan-Headers");
        }
    }

    private static string HeaderVersion(string headers)
    {
        var core = File.ReadAllText(Path.Combine(headers, "include", "vulkan", "vulkan_core.h"));
        var match = System.Text.RegularExpressions.Regex.Match(core, @"#define VK_HEADER_VERSION (\d+)", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        return match.Success ? match.Groups[1].Value : "unknown";
    }

    private static IEnumerable<GeneratedFile> Read(string folder) =>
        new DirectoryInfo(folder).EnumerateFiles("*.cs").Select(f => new GeneratedFile(f.Name, File.ReadAllText(f.FullName)));

    // The bindings project's own sources: everything except Generated/, bin/ and obj/.
    private static IEnumerable<GeneratedFile> EnumerateNonGeneratedFiles(string project, string output)
    {
        string[] excluded = [output, Path.Combine(project, "bin"), Path.Combine(project, "obj")];

        return Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
            .Where(f => !excluded.Any(e => f.StartsWith(e + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))
            .Select(f => new GeneratedFile(Path.GetRelativePath(project, f), File.ReadAllText(f)));
    }
    #endregion
}
