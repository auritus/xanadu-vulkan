// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Text.RegularExpressions;

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// Renames ClangSharp's layout tests (one class per struct, e.g. <c>VkInstanceCreateInfoTests</c>) like the bindings.
/// The tests only name types, so a token-level rename with <see cref="RenamePlan.TypeNames"/> suffices.
/// </summary>
internal static partial class LayoutTestRenamer
{
    /// <summary>
    /// Renames the layout tests.
    /// </summary>
    /// <param name="tests">
    /// ClangSharp's test files.
    /// </param>
    /// <param name="plan">
    /// The plan that renamed the bindings.
    /// </param>
    /// <param name="ns">
    /// Namespace of the bindings.
    /// </param>
    /// <param name="testNamespace">
    /// Namespace of the test project.
    /// </param>
    /// <returns>
    /// The renamed test files.
    /// </returns>
    public static IEnumerable<GeneratedFile> Apply(IEnumerable<GeneratedFile> tests, RenamePlan plan, string ns, string testNamespace)
    {
        foreach (GeneratedFile test in tests)
        {
            var type = Path.GetFileNameWithoutExtension(test.FileName);
            var content = Correct(type[..^TestSuffix.Length], test.Content);

            content = Identifier().Replace(content, m => Rename(m.Value, plan));
            content = content.Replace($"namespace {ns}.UnitTests;", $"namespace {testNamespace};", StringComparison.Ordinal);

            yield return new GeneratedFile(Rename(type, plan) + ".cs", content);
        }
    }

    /// <summary>
    /// Expected sizes that ClangSharp's test generator gets wrong, as C struct name to (ClangSharp's value, Clang's value).
    /// Clang's value is checked with <c>_Static_assert(sizeof(...) == value)</c> for the target and headers in vulkan.rsp;
    /// the bindings match it. Generation fails once ClangSharp's value changes, so a stale entry cannot hide a real error.
    /// </summary>
    internal static readonly Dictionary<string, (int ClangSharp, int Clang)> SizeCorrections = new(StringComparer.Ordinal)
    {
        ["StdVideoEncodeH265WeightTable"] = (194, 190),
    };

    #region Implementation
    private const string TestSuffix = "Tests";

    private static string Correct(string type, string content)
    {
        if (!SizeCorrections.TryGetValue(type, out (int ClangSharp, int Clang) size))
        {
            return content;
        }

        var wrong = $"Assert.Equal({size.ClangSharp}, sizeof({type}));";

        if (!content.Contains(wrong, StringComparison.Ordinal))
        {
            throw new GeneratorException($"The size correction for {type} no longer matches ClangSharp's test; check the size and remove it from {nameof(SizeCorrections)}.");
        }

        return content.Replace(wrong, $"Assert.Equal({size.Clang}, sizeof({type})); // ClangSharp expects {size.ClangSharp}; Clang computes {size.Clang}.", StringComparison.Ordinal);
    }

    // VkInstanceCreateInfo -> InstanceCreateInfo, VkInstanceCreateInfoTests -> InstanceCreateInfoTests
    private static string Rename(string identifier, RenamePlan plan)
    {
        if (plan.TypeNames.TryGetValue(identifier, out string? renamed))
        {
            return renamed;
        }

        return identifier.EndsWith(TestSuffix, StringComparison.Ordinal) && plan.TypeNames.TryGetValue(identifier[..^TestSuffix.Length], out renamed)
            ? renamed + TestSuffix
            : identifier;
    }

    [GeneratedRegex(@"\b[A-Za-z_][A-Za-z0-9_]*\b", RegexOptions.CultureInvariant)]
    private static partial Regex Identifier();
    #endregion
}
