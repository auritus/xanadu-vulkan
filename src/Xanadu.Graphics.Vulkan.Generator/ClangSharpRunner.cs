// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Xanadu.Graphics.Vulkan.Generator;

/// <summary>
/// Runs ClangSharpPInvokeGenerator (local dotnet tool) with vulkan.rsp. It emits types, enums, constants, the
/// function table VkCommands (one <c>delegate* unmanaged</c> field per command, --with-manual-import) and
/// xunit tests that check each struct's size against Clang's layout.
/// </summary>
internal static partial class ClangSharpRunner
{
    /// <summary>
    /// Runs ClangSharp on the headers in vulkan.rsp.
    /// </summary>
    /// <param name="root">
    /// The repository root, which holds vulkan.rsp.
    /// </param>
    /// <param name="ns">
    /// Namespace of the bindings.
    /// </param>
    /// <param name="registry">
    /// The handles and flags types to remap.
    /// </param>
    /// <param name="output">
    /// Folder for the bindings.
    /// </param>
    /// <param name="testOutput">
    /// Folder for the layout tests.
    /// </param>
    /// <param name="logFile">
    /// File for ClangSharp's output.
    /// </param>
    /// <exception cref="GeneratorException">
    /// The tool could not be restored, or ClangSharp reported an error.
    /// </exception>
    public static void Run(string root, string ns, Registry registry, string output, string testOutput, string logFile)
    {
        if (RunProcess(root, "dotnet", ["tool", "restore"], log: null) != 0)
        {
            throw new GeneratorException("dotnet tool restore failed.");
        }

        string[] handles = [.. registry.Handles.Order(StringComparer.Ordinal)];
        List<string> arguments =
        [
            "ClangSharpPInvokeGenerator", "@vulkan.rsp",
            "--namespace", ns,
            "--output", output,
            "--test-output", testOutput,
            "--generate", "tests-xunit",
            "--header-file", "templates/generated-header.txt",
            "--remap",
            // Handles become wrapper structs (VkBuffer instead of VkBuffer_T*), so they can be generic
            // type arguments (Span<VkBuffer>). The wrapped value is nint: with void* ClangSharp emits
            // conversions from byte/ushort that do not compile.
            .. handles.Select(h => $"{h}_T*={h}"),
            // Flags are typed: VkAccessFlags fields become VkAccessFlagBits (renamed to AccessFlags) instead of uint.
            // Bits that C has no enum for (64-bit flags, reserved flags) are added by FlagsSynthesizer.
            .. registry.Bitmasks.Select(b => $"{b.Name}={b.FlagBits}"),
            "VkBool32=Bool32",
            "--with-transparent-struct", .. handles.Select(h => $"{h}=nint"),
            "--exclude", .. handles.Select(h => $"{h}_T"),
        ];

        // The generator returns the number of diagnostics as exit code; only fail on real errors.
        Directory.CreateDirectory(Path.GetDirectoryName(logFile)!);
        RunProcess(root, "dotnet", arguments, logFile);

        if (Failure().IsMatch(File.ReadAllText(logFile)))
        {
            throw new GeneratorException($"ClangSharp failed, see {logFile}");
        }
    }

    #region Implementation
    [GeneratedRegex(@"^\s*Error|fatal error|^Skipping", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Failure();

    // Runs a process in the repository root; stdout and stderr go to log (or are discarded).
    private static int RunProcess(string root, string fileName, IEnumerable<string> arguments, string? log)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using TextWriter writer = log is null ? TextWriter.Null : new StreamWriter(log, append: false, Encoding.UTF8);
        using var process = new Process
        {
            StartInfo = startInfo
        };

        var sync = new Lock();

        process.OutputDataReceived += (_, e) => Write(e.Data);
        process.ErrorDataReceived += (_, e) => Write(e.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();

        return process.ExitCode;

        void Write(string? line)
        {
            if (line is not null)
            {
                lock (sync)
                {
                    writer.WriteLine(line);
                }
            }
        }
    }
    #endregion
}
