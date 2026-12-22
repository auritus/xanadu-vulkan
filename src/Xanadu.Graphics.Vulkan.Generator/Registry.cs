// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Xml.Linq;

namespace Xanadu.Graphics.Vulkan.Generator;

/// <summary>
/// The parts of vk.xml the generator needs (Vulkan API only, not Vulkan SC; aliases resolved).
/// </summary>
internal sealed class Registry
{
    /// <summary>
    /// Author tags such as KHR, EXT or NV that end extension names.
    /// </summary>
    public IReadOnlyList<string> VendorTags { get; }

    /// <summary>
    /// All flags types, including aliases.
    /// </summary>
    public IReadOnlyList<Bitmask> Bitmasks { get; }

    /// <summary>
    /// Handle types (VK_DEFINE_HANDLE, VK_DEFINE_NON_DISPATCHABLE_HANDLE), without aliases.
    /// </summary>
    public IReadOnlySet<string> Handles { get; }

    /// <summary>
    /// Struct name to the value its <c>sType</c> must have, e.g. <c>VkApplicationInfo</c> to
    /// <c>VK_STRUCTURE_TYPE_APPLICATION_INFO</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> StructureTypes { get; }

    /// <summary>
    /// Reads vk.xml from a file.
    /// </summary>
    /// <param name="path">
    /// The path of vk.xml.
    /// </param>
    /// <returns>
    /// The registry.
    /// </returns>
    public static Registry Load(string path) => Parse(File.ReadAllText(path));

    /// <summary>
    /// Reads vk.xml from its content.
    /// </summary>
    /// <param name="xml">
    /// The content of vk.xml.
    /// </param>
    /// <returns>
    /// The registry.
    /// </returns>
    public static Registry Parse(string xml)
    {
        var commands = new Dictionary<string, RegistryParam[]>(StringComparer.Ordinal);
        var aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        var root = XDocument.Parse(xml).Root;

        foreach (var command in root?.Element("commands")?.Elements("command") ?? [])
        {
            if (!IsVulkanApi(command))
            {
                continue;
            }

            if ((string?)command.Attribute("alias") is { } alias)
            {
                aliases[(string)command.Attribute("name")!] = alias;
                continue;
            }

            var name = command.Element("proto")!.Element("name")!.Value;

            commands[name] = [.. command.Elements("param").Where(IsVulkanApi).Select(ParseParam)];
        }

        foreach (KeyValuePair<string, string> alias in aliases)
        {
            if (commands.TryGetValue(alias.Value, out RegistryParam[]? target))
            {
                commands[alias.Key] = target;
            }
        }

        string[] tags = [.. (root?.Element("tags")?.Elements("tag") ?? []).Select(t => (string)t.Attribute("name")!)];

        var bitmasks = new Dictionary<string, Bitmask>(StringComparer.Ordinal);
        var bitmaskAliases = new Dictionary<string, string>(StringComparer.Ordinal);
        var handles = new HashSet<string>(StringComparer.Ordinal);
        var structureTypes = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (XElement type in root?.Element("types")?.Elements("type") ?? [])
        {
            if (!IsVulkanApi(type))
            {
                continue;
            }

            var alias = (string?)type.Attribute("alias");
            var name = (string?)type.Attribute("name") ?? type.Element("name")?.Value;

            switch ((string?)type.Attribute("category"))
            {
                case "bitmask" when alias is not null:
                    bitmaskAliases[name!] = alias;
                    break;

                case "bitmask":
                    var bits = (string?)type.Attribute("requires") ?? (string?)type.Attribute("bitvalues");
                    bitmasks[name!] = new Bitmask(name!, bits ?? FlagBitsName(name!), type.Element("type")?.Value == "VkFlags64");
                    break;

                case "handle" when alias is null:
                    handles.Add(name!);
                    break;

                case "struct" when alias is null:
                    var structType = type.Elements("member").FirstOrDefault(m => m.Element("name")?.Value == "sType");

                    if ((string?)structType?.Attribute("values") is { } value)
                    {
                        structureTypes[name!] = value;
                    }

                    break;
            }
        }

        foreach (KeyValuePair<string, string> alias in bitmaskAliases)
        {
            if (bitmasks.TryGetValue(alias.Value, out Bitmask? target))
            {
                bitmasks[alias.Key] = target with { Name = alias.Key };
            }
        }

        return new Registry(commands, tags, [.. bitmasks.Values], handles, structureTypes);
    }

    /// <summary>
    /// Gets the parameters of a command.
    /// </summary>
    /// <param name="command">
    /// The native command name, e.g. <c>vkCreateInstance</c>.
    /// </param>
    /// <param name="parameters">
    /// The parameters in declaration order, if the command is known.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if vk.xml describes the command; otherwise, <see langword="false"/>.
    /// </returns>
    public bool TryGetParams(string command, out RegistryParam[] parameters) => _commands.TryGetValue(command, out parameters!);

    #region Implementation
    private Registry(
        Dictionary<string, RegistryParam[]> commands,
        IReadOnlyList<string> vendorTags,
        IReadOnlyList<Bitmask> bitmasks,
        IReadOnlySet<string> handles,
        IReadOnlyDictionary<string, string> structureTypes)
    {
        _commands = commands;
        VendorTags = vendorTags;
        Bitmasks = bitmasks;
        Handles = handles;
        StructureTypes = structureTypes;
    }

    private readonly Dictionary<string, RegistryParam[]> _commands;

    // VkPipelineDynamicStateCreateFlags -> VkPipelineDynamicStateCreateFlagBits, VkFooFlags2KHR -> VkFooFlagBits2KHR
    private static string FlagBitsName(string flags)
    {
        int index = flags.LastIndexOf("Flags", StringComparison.Ordinal);

        return string.Concat(flags.AsSpan(0, index), "FlagBits", flags.AsSpan(index + "Flags".Length));
    }

    private static RegistryParam ParseParam(XElement param)
    {
        // Inner text is the C declaration, e.g. "const VkInstanceCreateInfo* pCreateInfo".
        var declaration = param.Value;
        var optional = (string?)param.Attribute("optional");

        return new RegistryParam(
            Name: param.Element("name")!.Value,
            IsConst: declaration.TrimStart().StartsWith("const ", StringComparison.Ordinal),
            PointerDepth: declaration.Count(c => c == '*'),
            IsFixedArray: declaration.Contains('[', StringComparison.Ordinal),
            Len: (string?)param.Attribute("len"),
            IsOptional: optional is not null && optional.Split(',')[0] == "true");
    }

    // Elements without "api" apply to every API; otherwise the list must contain "vulkan" (not only "vulkansc").
    private static bool IsVulkanApi(XElement element) => ((string?)element.Attribute("api")) switch
    {
        { } api => api.Split(',').Contains("vulkan"),
        _ => true
    };
    #endregion
}
