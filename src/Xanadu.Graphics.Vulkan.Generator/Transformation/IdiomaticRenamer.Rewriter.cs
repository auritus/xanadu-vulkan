// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xanadu.Graphics.Vulkan.Generator.Commands;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Xanadu.Graphics.Vulkan.Generator.Transformation;

internal static partial class IdiomaticRenamer
{
    // Rewrites one syntax tree; see Apply.
    private sealed class Rewriter(SemanticModel model, RenamePlan plan) : CSharpSyntaxRewriter
    {
        public override SyntaxNode? VisitCompilationUnit(CompilationUnitSyntax node)
        {
            var result = (CompilationUnitSyntax)base.VisitCompilationUnit(node)!;

            if (!_usesFlags || result.Usings.Any(u => u.Name?.ToString() == "System"))
            {
                return result;
            }

            // The header comment and #nullable are leading trivia of the first token; they stay on top.
            var system = ParseCompilationUnit("using System;" + Eol)
                .Usings[0]
                .WithLeadingTrivia(result.GetLeadingTrivia());

            return result.Usings.Count == 0
                ? result.WithLeadingTrivia(EndOfLine(Eol)).WithUsings(SingletonList(system))
                : result.AddUsings(system.WithLeadingTrivia());
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            SymbolInfo info = model.GetSymbolInfo(node);
            ISymbol? symbol = info.Symbol ?? info.CandidateSymbols.FirstOrDefault();
            if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
            {
                symbol = constructor.ContainingType;
            }

            // _deviceName_e__FixedBuffer -> FixedUtf8String256, _x_e__FixedBuffer -> FixedArray16<byte>
            if (symbol is not null && plan.FixedBuffers.TryGetValue(symbol, out (FixedArrayShape Shape, ITypeSymbol Element) buffer))
            {
                string element = plan.Names.TryGetValue(buffer.Element, out string? renamed) ? renamed : buffer.Element.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
                return ParseTypeName(buffer.Shape.FieldType(element)).WithTriviaFrom(node);
            }

            return symbol is not null && plan.Names.TryGetValue(symbol.OriginalDefinition, out string? name)
                ? node.WithIdentifier(Rename(node.Identifier, name))
                : node;
        }

        public override SyntaxNode? VisitStructDeclaration(StructDeclarationSyntax node)
        {
            INamedTypeSymbol? symbol = model.GetDeclaredSymbol(node);
            if (symbol is not null && plan.FixedBuffers.ContainsKey(symbol))
            {
                return null;
            }

            var result = (StructDeclarationSyntax)VisitType(node, n => base.VisitStructDeclaration(n))!;
            if (symbol is null)
            {
                return result;
            }

            if (plan.Handles.Contains(symbol))
            {
                result = WithoutComparable(result);
            }

            if (plan.StructureTypeDefaults.TryGetValue(symbol, out string? sType))
            {
                result = InsertAfterFields(result, StructureTypeConstructor(result.Identifier.ValueText, sType, Indentation(result)));
            }

            return result;
        }

        public override SyntaxNode? VisitEnumDeclaration(EnumDeclarationSyntax node)
        {
            INamedTypeSymbol? symbol = model.GetDeclaredSymbol(node);

            // Members are in a separated list, which a visitor cannot shorten; drop them afterwards, by position.
            int[] removed = [.. node.Members
                .Select((member, index) => (member, index))
                .Where(m => model.GetDeclaredSymbol(m.member) is { } s && plan.Removed.Contains(s))
                .Select(m => m.index)];

            var result = (EnumDeclarationSyntax)VisitType(node, n => base.VisitEnumDeclaration(n))!;

            if (removed.Length > 0)
            {
                result = result.RemoveNodes(removed.Select(i => result.Members[i]), SyntaxRemoveOptions.KeepNoTrivia)!;
            }

            if (symbol is not null && plan.EnumsWithoutNone.Contains(symbol))
            {
                result = WithNone(result);
            }

            if (symbol is not null && plan.FlagsEnums.Contains(symbol))
            {
                _usesFlags = true;
                result = WithFlagsAttribute(result);
            }

            return result;
        }

        public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node)
        {
            var result = (ClassDeclarationSyntax?)VisitType(node, n => base.VisitClassDeclaration(n));

            // ClangSharp puts the command fields into a static class, which does not compile with instance fields.
            // Sealed instead, so every VkInstance/VkDevice can have its own table.

            if (result is not null && node.Identifier.ValueText == CommandEmitter.ClassName)
            {
                result = result.WithModifiers(
                    TokenList(
                        result.Modifiers
                            .Select(m =>
                                m.IsKind(SyntaxKind.StaticKeyword)
                                    ? Token(m.LeadingTrivia, SyntaxKind.SealedKeyword, m.TrailingTrivia)
                                    : m)));
            }

            return result;
        }

        public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            var result = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
            var type = model.GetDeclaredSymbol(node)?.ContainingType;

            return type is not null && plan.Names.TryGetValue(type, out string? name) ? result.WithIdentifier(Rename(result.Identifier, name)) : result;
        }

        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node) =>
            IsRemoved(node) ? null : base.VisitMethodDeclaration(node);

        public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node) =>
            IsRemoved(node) ? null : base.VisitOperatorDeclaration(node);

        public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node)
        {
            if (IsRemoved(node))
            {
                return null;
            }

            var result = (ConversionOperatorDeclarationSyntax)base.VisitConversionOperatorDeclaration(node)!;
            return model.GetDeclaredSymbol(node) is { } symbol && plan.ExplicitConversions.Contains(symbol)
                ? result.WithImplicitOrExplicitKeyword(Token(result.ImplicitOrExplicitKeyword.LeadingTrivia, SyntaxKind.ExplicitKeyword, result.ImplicitOrExplicitKeyword.TrailingTrivia))
                : result;
        }

        public override SyntaxNode? VisitEnumMemberDeclaration(EnumMemberDeclarationSyntax node)
        {
            IFieldSymbol? symbol = model.GetDeclaredSymbol(node);
            var result = (EnumMemberDeclarationSyntax)base.VisitEnumMemberDeclaration(node)!;
            return symbol is not null && plan.Names.TryGetValue(symbol, out string? name) ? result.WithIdentifier(Rename(result.Identifier, name)) : result;
        }

        public override SyntaxNode? VisitFieldDeclaration(FieldDeclarationSyntax node) =>
            node.Declaration.Variables.All(v => model.GetDeclaredSymbol(v) is { } s && plan.Removed.Contains(s))
                ? null
                : base.VisitFieldDeclaration(node);

        public override SyntaxNode? VisitVariableDeclarator(VariableDeclaratorSyntax node)
        {
            ISymbol? symbol = model.GetDeclaredSymbol(node);
            var result = (VariableDeclaratorSyntax)base.VisitVariableDeclarator(node)!;
            return symbol is not null && plan.Names.TryGetValue(symbol, out string? name) ? result.WithIdentifier(Rename(result.Identifier, name)) : result;
        }

        public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node)
        {
            IPropertySymbol? symbol = model.GetDeclaredSymbol(node);
            if (symbol is not null && plan.Removed.Contains(symbol))
            {
                return null;
            }

            var result = (PropertyDeclarationSyntax)base.VisitPropertyDeclaration(node)!;
            return symbol is not null && plan.Names.TryGetValue(symbol, out string? name) ? result.WithIdentifier(Rename(result.Identifier, name)) : result;
        }

        public override SyntaxNode? VisitLiteralExpression(LiteralExpressionSyntax node)
        {
            if (_types.Count == 0 || !node.IsKind(SyntaxKind.StringLiteralExpression))
            {
                return node;
            }

            (Regex old, string name) = _types.Peek();

            var text = node.Token.ValueText;
            var replaced = old.Replace(text, name);

            return replaced == text
                ? node
                : node.WithToken(Literal(node.Token.LeadingTrivia, SymbolDisplay.FormatLiteral(replaced, quote: true), replaced, node.Token.TrailingTrivia));
        }

        #region Implementation
        // Old and new name of the renamed types being visited, to fix messages such as "obj is not an instance of VkBuffer.".
        private readonly Stack<(Regex Old, string New)> _types = new();

        // A [Flags] was added, which needs "using System;".
        private bool _usesFlags;

        private bool IsRemoved(SyntaxNode node) => model.GetDeclaredSymbol(node) is { } symbol && plan.Removed.Contains(symbol);

        private SyntaxNode? VisitType<T>(T node, Func<T, SyntaxNode?> visitChildren)
            where T : BaseTypeDeclarationSyntax
        {
            var symbol = model.GetDeclaredSymbol(node);
            if (symbol is null || !plan.Names.TryGetValue(symbol, out string? name))
            {
                return visitChildren(node);
            }

            _types.Push((new Regex($@"\b{Regex.Escape(symbol.Name)}\b", RegexOptions.CultureInvariant), name));

            var result = (T)visitChildren(node)!;

            _types.Pop();

            return result.WithIdentifier(Rename(result.Identifier, name));
        }

        private static SyntaxToken Rename(SyntaxToken token, string name) => Identifier(token.LeadingTrivia, name, token.TrailingTrivia);

        // Handles have no order: drop IComparable and IComparable<T> (their members are removed via the plan).
        private static StructDeclarationSyntax WithoutComparable(StructDeclarationSyntax node)
        {
            if (node.BaseList is null)
            {
                return node;
            }

            BaseTypeSyntax[] kept = [.. node.BaseList.Types.Where(t => t.Type is not (IdentifierNameSyntax { Identifier.ValueText: "IComparable" } or GenericNameSyntax { Identifier.ValueText: "IComparable" }))];

            if (kept.Length == 0)
            {
                return node.WithBaseList(null);
            }

            kept[0] = kept[0].WithoutLeadingTrivia();

            return node.WithBaseList(node.BaseList.WithTypes(SeparatedList(kept, kept.Skip(1).Select(_ => Token(SyntaxKind.CommaToken).WithTrailingTrivia(Space)))));
        }

        // Flags enums need a zero value.
        private static EnumDeclarationSyntax WithNone(EnumDeclarationSyntax node)
        {
            SeparatedSyntaxList<EnumMemberDeclarationSyntax> members = node.Members;
            var indentation = members.Count > 0 ? members[0].GetLeadingTrivia() : TriviaList(Whitespace("    "));
            var lineEnd = members.SeparatorCount > 0 ? members.GetSeparator(0).TrailingTrivia : node.OpenBraceToken.TrailingTrivia;

            var none = EnumMemberDeclaration(Identifier(indentation, "None", TriviaList(Space)))
                .WithEqualsValue(
                    EqualsValueClause(Token(TriviaList(), SyntaxKind.EqualsToken, TriviaList(Space)),
                    LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(0))));

            var list = NodeOrTokenList(none, Token(TriviaList(), SyntaxKind.CommaToken, lineEnd)).AddRange(members.GetWithSeparators());

            return node.WithMembers(SeparatedList<EnumMemberDeclarationSyntax>(list));
        }

        private static EnumDeclarationSyntax WithFlagsAttribute(EnumDeclarationSyntax node)
        {
            var flags = AttributeList(SingletonSeparatedList(Attribute(IdentifierName("Flags"))))
                .WithLeadingTrivia(node.GetLeadingTrivia())
                .WithTrailingTrivia(EndOfLine(Eol));

            node = node.WithoutLeadingTrivia();

            return node.WithAttributeLists(node.AttributeLists.Insert(0, flags));
        }

        private static StructDeclarationSyntax InsertAfterFields(StructDeclarationSyntax node, MemberDeclarationSyntax member)
        {
            int last = node.Members.LastIndexOf(m => m is FieldDeclarationSyntax or PropertyDeclarationSyntax);

            return node.WithMembers(node.Members.Insert(last + 1, member));
        }

        // `new InstanceCreateInfo { ... }` sets SType; default(InstanceCreateInfo), arrays and stackalloc do not run constructors.
        private static MemberDeclarationSyntax StructureTypeConstructor(string type, string sType, string indent) => ParseMember($"""
            {Eol}{indent}/// <summary>Creates the struct with <see cref="SType"/> set to <see cref="{sType}"/>.</summary>
            {indent}public {type}()
            {indent}{"{"}
            {indent}    SType = {sType};
            {indent}{"}"}

            """);

        private static MemberDeclarationSyntax ParseMember(string text) =>
            ParseMemberDeclaration(text.ReplaceLineEndings(Eol)) ?? throw new InvalidOperationException("Invalid member: " + text);

        // Indentation of the members of a type, from its first member.
        private static string Indentation(TypeDeclarationSyntax node) =>
            node.Members.FirstOrDefault()?.GetLeadingTrivia().LastOrDefault(t => t.IsKind(SyntaxKind.WhitespaceTrivia)).ToString() is { Length: > 0 } indent
                ? indent
                : "    ";
        #endregion
    }
}
