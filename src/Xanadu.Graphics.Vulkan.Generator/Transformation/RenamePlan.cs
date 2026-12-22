// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xanadu.Graphics.Vulkan.Generator.Commands;
using Xanadu.Graphics.Vulkan.Generator.Naming;

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

/// <summary>
/// What <see cref="IdiomaticRenamer"/> changes in the ClangSharp output: new names, dropped declarations and additions.
/// Symbols are those of the compilation the plan was created from.
/// </summary>
internal sealed partial class RenamePlan
{
    /// <summary>
    /// ClangSharp's class for constants and macros.
    /// </summary>
    public const string ConstantsClass = "Vk";

    /// <summary>
    /// New name per symbol. Dropped duplicates map to the name of the member they duplicate.
    /// </summary>
    public Dictionary<ISymbol, string> Names { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Declarations to drop: <c>*_MAX_ENUM</c> members, aliases that would duplicate a name, preprocessor-only macros,
    /// 64-bit flag constants (now enums), and handle conversions from numbers.
    /// </summary>
    public HashSet<ISymbol> Removed { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Old to new name of every renamed top-level type, e.g. for file names.
    /// </summary>
    public Dictionary<string, string> TypeNames { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Enums of flag bits: get <c>[Flags]</c>.
    /// </summary>
    public HashSet<ISymbol> FlagsEnums { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Flag enums without a zero member: get <c>None = 0</c>.
    /// </summary>
    public HashSet<ISymbol> EnumsWithoutNone { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Handle types: lose <see cref="IComparable"/>, keep only explicit conversions to and from <c>nint</c>.
    /// </summary>
    public HashSet<ISymbol> Handles { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Implicit <c>nint</c> conversions of handles that become explicit.
    /// </summary>
    public HashSet<ISymbol> ExplicitConversions { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// Structs with an <c>sType</c>, to the value a parameterless constructor sets, e.g. <c>StructureType.ApplicationInfo</c>.
    /// </summary>
    public Dictionary<ISymbol, string> StructureTypeDefaults { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// ClangSharp's nested inline array per C array field (<c>_deviceName_e__FixedBuffer</c>), to the shared type that replaces it
    /// (<c>FixedUtf8String256</c>, <c>FixedArray16&lt;byte&gt;</c>, <c>FixedArray15x2&lt;sbyte&gt;</c>). The nested types are removed.
    /// </summary>
    public Dictionary<ISymbol, (FixedArrayShape Shape, ITypeSymbol Element)> FixedBuffers { get; } = new(SymbolEqualityComparer.Default);

    /// <summary>
    /// The shared inline array types to emit (<see cref="FixedArrayEmitter"/>).
    /// </summary>
    public HashSet<FixedArrayShape> FixedArrays { get; } = [];

    /// <summary>
    /// Name clashes the rules cannot resolve; the plan is unusable unless this is empty.
    /// </summary>
    public List<string> Errors { get; } = [];

    /// <summary>
    /// Plans the renames for the ClangSharp output.
    /// </summary>
    /// <param name="compilation">
    /// The ClangSharp output, plus the synthesized flag enums.
    /// </param>
    /// <param name="ns">
    /// Namespace of the bindings.
    /// </param>
    /// <param name="naming">
    /// The naming rules.
    /// </param>
    /// <param name="registry">
    /// The parts of vk.xml the rules need.
    /// </param>
    /// <returns>
    /// The plan; check <see cref="Errors"/> before applying it.
    /// </returns>
    public static RenamePlan Create(Compilation compilation, string ns, VulkanNaming naming, Registry registry)
    {
        var plan = new RenamePlan(naming, registry);
        var target = compilation.GlobalNamespace.FindNamespace(ns)
            ?? throw new GeneratorException($"Namespace {ns} not found in the ClangSharp output.");

        var enums = target.GetTypeMembers()
            .Where(t => t.TypeKind == TypeKind.Enum)
            .Select(t => t.Name)
            .ToHashSet(StringComparer.Ordinal);

        var typeNames = new Dictionary<string, ISymbol>(StringComparer.Ordinal);

        foreach (INamedTypeSymbol type in target.GetTypeMembers())
        {
            var name = type.Name;

            if (type.Name == ConstantsClass)
            {
                plan.PlanConstants(type, enums);
            }
            else if (type.Name == CommandEmitter.ClassName)
            {
                plan.PlanCommandTable(type);
            }
            else if (!IsAttribute(type))
            {
                name = naming.TypeName(type.Name);
                if (type.TypeKind == TypeKind.Enum)
                {
                    plan.PlanEnum(type);
                }
                else if (type.TypeKind == TypeKind.Struct)
                {
                    plan.PlanStruct(type, name);
                }
            }

            plan.Add(typeNames, type, name, static (_, _) => false);

            if (name != type.Name)
            {
                plan.TypeNames[type.Name] = name;
            }
        }

        return plan;
    }

    /// <summary>
    /// <c>[NativeTypeName("const VkAccessFlagBits2")] public const ulong VK_ACCESS_2_...</c> to <c>VkAccessFlagBits2</c>.
    /// </summary>
    /// <param name="field">
    /// A field of ClangSharp's constants class.
    /// </param>
    /// <returns>
    /// The FlagBits type of a flag bit constant; otherwise, <see langword="null"/>.
    /// </returns>
    public static string? FlagBitsConstantType(IFieldSymbol field)
    {
        var match = FlagBitsConstant().Match(NativeTypeName(field) ?? "");

        return field.IsConst && match.Success ? match.Groups[1].Value : null;
    }

    #region Implementation
    private RenamePlan(VulkanNaming naming, Registry registry)
    {
        _naming = naming;
        _registry = registry;
    }

    private readonly VulkanNaming _naming;
    private readonly Registry _registry;

    // Function table: the fields keep their native name with a "_" prefix (_vkCreateInstance); CommandEmitter adds the public methods.
    private void PlanCommandTable(INamedTypeSymbol type)
    {
        foreach (IFieldSymbol field in type.GetMembers().OfType<IFieldSymbol>())
        {
            if (field.Name.StartsWith("vk", StringComparison.Ordinal))
            {
                Names[field] = "_" + field.Name;
            }
        }
    }

    private void PlanEnum(INamedTypeSymbol type)
    {
        IFieldSymbol[] members = [.. type.GetMembers().OfType<IFieldSymbol>()];

        var seen = new Dictionary<string, ISymbol>(StringComparer.Ordinal);

        // Members with a value of their own first, so that on a clash the alias (X = Y) is the one dropped.
        foreach (IFieldSymbol member in members.OrderBy(IsAlias))
        {
            if (MaxEnum().IsMatch(member.Name))
            {
                Removed.Add(member);
                continue;
            }

            Add(seen, member, _naming.EnumMemberName(member.Name, type.Name), SameValue);
        }

        if (type.Name.Contains("FlagBits", StringComparison.Ordinal))
        {
            FlagsEnums.Add(type);

            if (!members.Any(m => !Removed.Contains(m) && IsZero(m.ConstantValue)) && !seen.ContainsKey("None"))
            {
                EnumsWithoutNone.Add(type);
            }
        }
    }

    private void PlanConstants(INamedTypeSymbol type, HashSet<string> enums)
    {
        var seen = new Dictionary<string, ISymbol>(StringComparer.Ordinal);

        foreach (ISymbol member in type.GetMembers()
            .Where(m => !m.IsImplicitlyDeclared && m is IFieldSymbol or IPropertySymbol)
            .OrderBy(IsAlias))
        {
            // 64-bit flag bits are enum members now (FlagsSynthesizer).
            var movedToEnum = member is IFieldSymbol field && FlagBitsConstantType(field) is { } flagBits && enums.Contains(flagBits);
            if (movedToEnum || IsPreprocessorOnly(member))
            {
                Removed.Add(member);
                continue;
            }

            Add(seen, member, VulkanNaming.ConstantName(member.Name), SameValue);
        }
    }

    private void PlanStruct(INamedTypeSymbol type, string typeName)
    {
        if (_registry.Handles.Contains(type.Name))
        {
            PlanHandle(type);
        }

        if (_registry.StructureTypes.TryGetValue(type.Name, out string? sType) && !type.GetMembers("sType").IsEmpty)
        {
            StructureTypeDefaults[type] = $"{_naming.TypeName("VkStructureType")}.{_naming.EnumMemberName(sType, "VkStructureType")}";
        }

        // Fields and bitfield properties from C are camelCase. ClangSharp's own members (_bitfield1, Value, e0 in nested buffers) stay.
        var seen = new Dictionary<string, ISymbol>(StringComparer.Ordinal) { [typeName] = type };

        foreach (ISymbol member in type.GetMembers())
        {
            if (member.IsImplicitlyDeclared || member is IMethodSymbol { MethodKind: not MethodKind.Ordinary })
            {
                continue;
            }

            if (member is IFieldSymbol { Type: INamedTypeSymbol buffer } field && SymbolEqualityComparer.Default.Equals(buffer.ContainingType, type))
            {
                PlanFixedBuffer(field, buffer);
            }

            var name = member is IFieldSymbol or IPropertySymbol && char.IsLower(member.Name[0])
                ? VulkanNaming.MemberName(member.Name)
                : member.Name;

            // Overloads share a name legitimately.
            if (member is IMethodSymbol && seen.TryGetValue(name, out ISymbol? existing) && existing is IMethodSymbol)
            {
                continue;
            }

            Add(seen, member, name, static (_, _) => false);
        }
    }

    // Handles are opaque: Buffer b = 5; must not compile, and they have no order.
    private void PlanHandle(INamedTypeSymbol type)
    {
        Handles.Add(type);

        foreach (IMethodSymbol method in type.GetMembers().OfType<IMethodSymbol>())
        {
            switch (method.MethodKind)
            {
                case MethodKind.Conversion when method.Parameters[0].Type.SpecialType == SpecialType.System_IntPtr || method.ReturnType.SpecialType == SpecialType.System_IntPtr:
                    if (method.Name == "op_Implicit")
                    {
                        ExplicitConversions.Add(method);
                    }

                    break;

                case MethodKind.Conversion:
                case MethodKind.UserDefinedOperator when method.Name is "op_LessThan" or "op_LessThanOrEqual" or "op_GreaterThan" or "op_GreaterThanOrEqual":
                case MethodKind.Ordinary when method.Name == "CompareTo":
                    Removed.Add(method);
                    break;
            }
        }
    }

    // [NativeTypeName("int8_t[15][2]")] public _x_e__FixedBuffer x; with [InlineArray(15 * 2)] struct _x_e__FixedBuffer { public sbyte e0_0; }.
    // Arrays of handles come as struct _x_e__FixedBuffer { public PhysicalDevice e0; ... e31; } instead, with an unchecked pointer indexer.
    private void PlanFixedBuffer(IFieldSymbol field, INamedTypeSymbol buffer)
    {
        IFieldSymbol[] elements = [.. buffer.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic)];

        if (elements.Length == 0 || elements.Any(e => !SymbolEqualityComparer.Default.Equals(e.Type, elements[0].Type)))
        {
            return;
        }

        var element = elements[0].Type;
        var length = buffer.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == "InlineArrayAttribute")?.ConstructorArguments[0].Value as int? ?? 0;

        if (length == 0 && elements.Select((e, i) => e.Name == $"e{i}").All(matches => matches))
        {
            length = elements.Length;
        }
        else if (length == 0 || elements.Length != 1)
        {
            return;
        }

        var nativeType = NativeTypeName(field) ?? string.Empty;
        int[] dimensions = [.. ArrayDimension().Matches(nativeType).Select(m => int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))];

        FixedArrayShape shape = dimensions switch
        {
            [_] when nativeType.StartsWith("char[", StringComparison.Ordinal) => new(FixedArrayKind.Utf8String, length, 1),
            [int rows, int columns] when rows * columns == length => new(FixedArrayKind.Array2D, rows, columns),
            _ => new(FixedArrayKind.Array, length, 1),
        };

        FixedBuffers[buffer] = (shape, element);
        FixedArrays.Add(shape);
        Removed.Add(buffer);
    }

    // Registers a name in a scope. A clash with an equal value drops the later member; any other clash is an error.
    private void Add(Dictionary<string, ISymbol> scope, ISymbol symbol, string name, Func<ISymbol, ISymbol, bool> isDuplicate)
    {
        if (scope.TryGetValue(name, out ISymbol? kept))
        {
            if (isDuplicate(kept, symbol))
            {
                Removed.Add(symbol);
                Names[symbol] = name;
            }
            else
            {
                Errors.Add($"{Describe(symbol)} and {Describe(kept)} would both be named {name}.");
            }

            return;
        }

        scope[name] = symbol;

        if (name != symbol.Name)
        {
            Names[symbol] = name;
        }
    }

    private static bool SameValue(ISymbol kept, ISymbol duplicate) => (kept, duplicate) switch
    {
        (IFieldSymbol { HasConstantValue: true } a, IFieldSymbol { HasConstantValue: true } b) => Equals(a.ConstantValue, b.ConstantValue),
        (IPropertySymbol a, IPropertySymbol b) => ExpressionBody(a) is { } x && x == ExpressionBody(b),
        _ => false,
    };

    private static bool IsZero(object? value) => value switch
    {
        int i => i == 0,
        uint u => u == 0,
        long l => l == 0,
        ulong u => u == 0,
        _ => false,
    };

    private static string? NativeTypeName(ISymbol symbol) =>
        symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == "NativeTypeNameAttribute")?.ConstructorArguments.FirstOrDefault().Value as string;

    private static string? ExpressionBody(IPropertySymbol property) =>
        (property.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as PropertyDeclarationSyntax)?.ExpressionBody?.Expression.ToString();

    // X = Y, where Y is another member.
    private static bool IsAlias(ISymbol symbol)
    {
        SyntaxNode? syntax = symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax();
        ExpressionSyntax? value = syntax switch
        {
            EnumMemberDeclarationSyntax member => member.EqualsValue?.Value,
            VariableDeclaratorSyntax variable => variable.Initializer?.Value,
            _ => null,
        };
        return value is IdentifierNameSyntax or MemberAccessExpressionSyntax;
    }

    // Macros that only matter to the C preprocessor: include guards (VULKAN_CORE_H_) and feature tests (VK_VERSION_1_0, VK_KHR_surface).
    private static bool IsPreprocessorOnly(ISymbol member) =>
        member is IFieldSymbol { HasConstantValue: true, ConstantValue: 1 } field &&
        (field.Name.EndsWith("_H_", StringComparison.Ordinal) || field.Name.Any(char.IsLower) || VersionFeatureMacro().IsMatch(field.Name));

    [GeneratedRegex(@"^VK(SC)?_VERSION_\d+_\d+$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionFeatureMacro();

    [GeneratedRegex(@"\[(\d+)\]", RegexOptions.CultureInvariant)]
    private static partial Regex ArrayDimension();

    [GeneratedRegex(@"^const (Vk\w*FlagBits\w*)$", RegexOptions.CultureInvariant)]
    private static partial Regex FlagBitsConstant();

    // Forces 32-bit enums in C; VK_RESULT_MAX_ENUM, VK_DEBUG_UTILS_MESSAGE_SEVERITY_FLAG_BITS_MAX_ENUM_EXT.
    [GeneratedRegex(@"_MAX_ENUM(_[A-Z]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex MaxEnum();

    private static bool IsAttribute(INamedTypeSymbol type) => type.BaseType?.ToDisplayString() == "System.Attribute";

    private static string Describe(ISymbol symbol) => symbol.ContainingType is { } type ? $"{type.Name}.{symbol.Name}" : symbol.Name;
    #endregion
}
