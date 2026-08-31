using System.Collections.Immutable;
using System.Composition;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;

namespace Dev.Time.Tracker.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(Ca1826UseIndexerCodeFixProvider))]
[Shared]
public sealed class Ca1826UseIndexerCodeFixProvider : CodeFixProvider
{
    public const string DiagnosticId = "CA1826";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(DiagnosticId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var invocation = node.FirstAncestorOrSelf<InvocationExpressionSyntax>();
            if (invocation?.Expression is not MemberAccessExpressionSyntax member)
            {
                continue;
            }

            if (invocation.ArgumentList.Arguments.Count > 0)
            {
                continue;
            }

            var methodName = member.Name.Identifier.ValueText;
            var title = methodName switch
            {
                "First" or "Last" or "FirstOrDefault" or "LastOrDefault" => "Use indexer",
                "Count" => "Use Count property",
                _ => null
            };
            if (title is null)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    cancellationToken => ApplyAsync(context.Document, invocation, methodName, cancellationToken),
                    $"{nameof(Ca1826UseIndexerCodeFixProvider)}.{methodName}"),
                diagnostic);
        }
    }

    private static async Task<Document> ApplyAsync(
        Document document,
        InvocationExpressionSyntax invocation,
        string methodName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || invocation.Expression is not MemberAccessExpressionSyntax member)
        {
            return document;
        }

        var receiver = member.Expression.WithoutTrivia();
        var replacement = methodName switch
        {
            "Count" => SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                receiver,
                SyntaxFactory.IdentifierName("Count")),
            "First" => ElementAccess(receiver, IndexLiteral(0)),
            "Last" => ElementAccess(receiver, HatIndex(1)),
            "FirstOrDefault" => OrDefault(receiver, first: true),
            "LastOrDefault" => OrDefault(receiver, first: false),
            _ => invocation
        };

        replacement = replacement
            .WithTriviaFrom(invocation)
            .WithAdditionalAnnotations(Formatter.Annotation);

        return document.WithSyntaxRoot(root.ReplaceNode(invocation, replacement));
    }

    private static ExpressionSyntax OrDefault(ExpressionSyntax receiver, bool first)
    {
        var pattern = first ? "[var firstItem, ..] ? firstItem" : "[.., var lastItem] ? lastItem";
        return SyntaxFactory.ParseExpression($"({receiver} is {pattern} : default)");
    }

    private static ElementAccessExpressionSyntax ElementAccess(ExpressionSyntax receiver, ExpressionSyntax index) =>
        SyntaxFactory.ElementAccessExpression(
            receiver,
            SyntaxFactory.BracketedArgumentList(
                SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(index))));

    private static ExpressionSyntax IndexLiteral(int value) =>
        SyntaxFactory.LiteralExpression(
            SyntaxKind.NumericLiteralExpression,
            SyntaxFactory.Literal(value));

    private static ExpressionSyntax HatIndex(int value) =>
        SyntaxFactory.PrefixUnaryExpression(
            SyntaxKind.IndexExpression,
            SyntaxFactory.LiteralExpression(
                SyntaxKind.NumericLiteralExpression,
                SyntaxFactory.Literal(value)));
}