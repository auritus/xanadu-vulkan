// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Text;

namespace Xanadu.Graphics.Vulkan.Generator.Naming;

/// <summary>
/// Maps Vulkan C names to idiomatic C# names, e.g. <c>VkInstanceCreateInfo</c> to <c>InstanceCreateInfo</c>,
/// <c>VK_STRUCTURE_TYPE_APPLICATION_INFO</c> to <c>ApplicationInfo</c> and <c>pNext</c> to <c>PNext</c>.
/// </summary>
/// <remarks>
/// Vendor tags (KHR, EXT, NV, ...) come from the <c>&lt;tags&gt;</c> of vk.xml and are title-cased when they end a name.
/// </remarks>
internal sealed class VulkanNaming
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VulkanNaming"/> class.
    /// </summary>
    /// <param name="vendorTags">
    /// The vendor tags of vk.xml, e.g. KHR, EXT and NV.
    /// </param>
    public VulkanNaming(IEnumerable<string> vendorTags)
    {
        _vendorTags = [.. vendorTags.Distinct(StringComparer.Ordinal).OrderByDescending(t => t.Length).ThenBy(t => t, StringComparer.Ordinal)];
        _vendorTagSet = new HashSet<string>(_vendorTags, StringComparer.Ordinal);
    }

    /// <summary>
    /// <c>VkBufferUsageFlagBits</c> to <c>BufferUsageFlags</c>, <c>VkSurfaceKHR</c> to <c>SurfaceKhr</c>. Names without the Vk prefix stay.
    /// </summary>
    public string TypeName(string name)
    {
        if (!HasPrefix(name, "Vk"))
        {
            return name;
        }

        string result = name[2..];
        int flagBits = result.IndexOf("FlagBits", StringComparison.Ordinal);
        if (flagBits >= 0)
        {
            result = string.Concat(result.AsSpan(0, flagBits), "Flags", result.AsSpan(flagBits + "FlagBits".Length));
        }

        return TitleCaseVendorSuffix(result);
    }

    /// <summary>
    /// <c>vkCreateDebugUtilsMessengerEXT</c> to <c>CreateDebugUtilsMessengerExt</c>.
    /// </summary>
    public string CommandName(string name) => TitleCaseVendorSuffix(HasPrefix(name, "vk") ? name[2..] : name);

    /// <summary>
    /// Struct members: camelCase to PascalCase, e.g. <c>pNext</c> to <c>PNext</c>, <c>ppEnabledLayerNames</c> to <c>PpEnabledLayerNames</c>.
    /// </summary>
    public static string MemberName(string name) =>
        name.Length > 0 && char.IsLower(name[0]) ? char.ToUpperInvariant(name[0]) + name[1..] : name;

    /// <summary>
    /// Command parameters: the pointer prefix is dropped, e.g. <c>pCreateInfo</c> to <c>createInfo</c>, <c>ppData</c> to <c>data</c>.
    /// </summary>
    public static string ParameterName(string name)
    {
        int prefix = HasPrefix(name, "pp") ? 2 : HasPrefix(name, "p") ? 1 : 0;
        return prefix == 0 ? name : char.ToLowerInvariant(name[prefix]) + name[(prefix + 1)..];
    }

    /// <summary>
    /// Enum members: the prefix that repeats the enum name is dropped, as is <c>_BIT</c> for flags.
    /// <c>VK_STRUCTURE_TYPE_APPLICATION_INFO</c> in <c>VkStructureType</c> becomes <c>ApplicationInfo</c>,
    /// <c>VK_SHADER_STAGE_RAYGEN_BIT_KHR</c> in <c>VkShaderStageFlagBits</c> becomes <c>RaygenKhr</c>.
    /// </summary>
    /// <param name="value">
    /// Native member name.
    /// </param>
    /// <param name="enumName">
    /// Native or converted enum name; a name containing FlagBits or ending in Flags is a bitmask.
    /// </param>
    public string EnumMemberName(string value, string enumName)
    {
        bool isBitmask = enumName.Contains("FlagBits", StringComparison.Ordinal) || enumName.EndsWith("Flags", StringComparison.Ordinal);
        List<string> segments = [.. value.Split('_', StringSplitOptions.RemoveEmptyEntries)];
        if (segments.Count > 1 && segments[0] == "VK")
        {
            segments.RemoveAt(0);
        }

        string? lastPrefixWord = null;
        int prefixLength = MatchEnumPrefix(segments, EnumPrefixKey(enumName));
        if (prefixLength > 0 && prefixLength < segments.Count)
        {
            lastPrefixWord = segments.Take(prefixLength).LastOrDefault(s => !char.IsDigit(s[0]));
            segments.RemoveRange(0, prefixLength);
        }

        string? vendor = null;
        if (segments.Count > 1 && _vendorTagSet.Contains(segments[^1]))
        {
            vendor = segments[^1];
            segments.RemoveAt(segments.Count - 1);
        }

        if (isBitmask && segments.Count > 1 && segments[^1] == "BIT")
        {
            segments.RemoveAt(segments.Count - 1);
        }

        string result = ToPascalCase(segments);

        // Identifiers cannot start with a digit: VK_IMAGE_TYPE_2D becomes Type2D, VK_IMAGE_CREATE_2_2D_ARRAY_COMPATIBLE_BIT_KHR Create2DArrayCompatibleKhr.
        if (char.IsDigit(result[0]))
        {
            result = ToPascalCase([lastPrefixWord ?? "_"]) + result;
        }

        return vendor is null ? result : result + TitleCase(vendor);
    }

    /// <summary>
    /// Constants and macros: <c>VK_MAX_EXTENSION_NAME_SIZE</c> to <c>MaxExtensionNameSize</c>.
    /// </summary>
    public static string ConstantName(string name)
    {
        string result = ToPascalCase(name.Split('_', StringSplitOptions.RemoveEmptyEntries).SkipWhile((s, i) => i == 0 && s == "VK").ToList());
        return char.IsDigit(result[0]) ? "_" + result : result;
    }

    /// <summary>
    /// SCREAMING_SNAKE_CASE to PascalCase. Letter runs of up to two characters inside a segment with digits keep their
    /// casing (<c>R8G8B8A8</c>, <c>BC1</c>, <c>AV1</c>, <c>4x4</c>), longer runs are title-cased (<c>MAINTENANCE1</c> to <c>Maintenance1</c>).
    /// Two numbers in a row stay separated: <c>API_VERSION_1_3</c> becomes <c>ApiVersion1_3</c>.
    /// </summary>
    public static string ScreamingSnakeToPascalCase(string name) =>
        ToPascalCase(name.Split('_', StringSplitOptions.RemoveEmptyEntries));

    #region Implementation
    // Longest first, so NVX wins over NV.
    private readonly string[] _vendorTags;
    private readonly HashSet<string> _vendorTagSet;

    private static string ToPascalCase(IReadOnlyList<string> segments)
    {
        var sb = new StringBuilder();
        foreach (string segment in segments)
        {
            if (sb.Length > 0 && char.IsDigit(sb[^1]) && char.IsDigit(segment[0]))
            {
                sb.Append('_');
            }

            bool hasDigit = segment.Any(char.IsDigit);
            int i = 0;
            while (i < segment.Length)
            {
                int start = i;
                bool isDigitRun = char.IsDigit(segment[i]);
                while (i < segment.Length && char.IsDigit(segment[i]) == isDigitRun)
                {
                    i++;
                }

                ReadOnlySpan<char> run = segment.AsSpan(start, i - start);
                if (isDigitRun || (hasDigit && run.Length <= 2))
                {
                    sb.Append(run);
                }
                else
                {
                    sb.Append(char.ToUpperInvariant(run[0]));
                    foreach (char c in run[1..])
                    {
                        sb.Append(char.ToLowerInvariant(c));
                    }
                }
            }
        }

        return sb.ToString();
    }

    // The enum name without Vk, vendor tag and Flags/FlagBits, uppercase: VkDebugUtilsMessageSeverityFlagBitsEXT to DEBUGUTILSMESSAGESEVERITY.
    private string EnumPrefixKey(string enumName)
    {
        string name = HasPrefix(enumName, "Vk") ? enumName[2..] : enumName;
        foreach (string tag in _vendorTags)
        {
            if (name.Length > tag.Length && name.EndsWith(tag, StringComparison.OrdinalIgnoreCase))
            {
                name = name[..^tag.Length];
                break;
            }
        }

        // Keep a trailing number: VkAccessFlagBits2 has members VK_ACCESS_2_*.
        int digits = name.Length;
        while (digits > 0 && char.IsDigit(name[digits - 1]))
        {
            digits--;
        }

        string number = name[digits..];
        string stem = name[..digits];
        foreach (string suffix in (ReadOnlySpan<string>)["FlagBits", "Flags"])
        {
            if (stem.EndsWith(suffix, StringComparison.Ordinal))
            {
                stem = stem[..^suffix.Length];
                break;
            }
        }

        return (stem + number).ToUpperInvariant();
    }

    // Number of leading segments that spell the key, ignoring underscores; 0 when they do not.
    private static int MatchEnumPrefix(List<string> segments, string key)
    {
        int length = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            string segment = segments[i];
            if (length + segment.Length > key.Length || string.CompareOrdinal(key, length, segment, 0, segment.Length) != 0)
            {
                return 0;
            }

            length += segment.Length;
            if (length == key.Length)
            {
                return i + 1;
            }
        }

        return 0;
    }

    private string TitleCaseVendorSuffix(string name)
    {
        foreach (string tag in _vendorTags)
        {
            if (name.Length <= tag.Length || !name.EndsWith(tag, StringComparison.Ordinal))
            {
                continue;
            }

            // The tag must start a new word: DebugUtilsMessengerEXT, Surface2KHR, but not an acronym that only ends in the tag.
            char before = name[^(tag.Length + 1)];
            if (!char.IsUpper(before) || (name.Length > tag.Length + 1 && char.IsLower(name[^(tag.Length + 2)])))
            {
                return name[..^tag.Length] + TitleCase(tag);
            }
        }

        return name;
    }

    private static bool HasPrefix(string name, string prefix) =>
        name.Length > prefix.Length && name.StartsWith(prefix, StringComparison.Ordinal) && char.IsUpper(name[prefix.Length]);

    private static string TitleCase(string s) => char.ToUpperInvariant(s[0]) + s[1..].ToLowerInvariant();
    #endregion
}
