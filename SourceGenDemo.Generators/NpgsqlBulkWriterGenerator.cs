using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using SourceGenDemo.Generators.Models;
using SourceGenDemo.Generators.Resources;
using System.Text;

namespace SourceGenDemo.Generators;

[Generator()]
internal sealed class NpgsqlBulkWriterGenerator : IIncrementalGenerator
{
    private const string NpgsqlBulkAttributeName = "NpgsqlBulkEntityAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context
        .RegisterPostInitializationOutput(i =>
        {
            i.AddEmbeddedAttributeDefinition();
            i.AddSource(NpgsqlBulkAttributeName + ".g.cs", ResourcesHelper.ReadResource("NpgsqlBulkEntityAttribute.cs"));
        });

        var dbContextInfoProvider = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) =>
                node is ClassDeclarationSyntax classDeclaration &&
                classDeclaration.BaseList != null &&
                classDeclaration.BaseList.Types.OfType<SimpleBaseTypeSyntax>().Any(
                    static sbts => sbts.Type is IdentifierNameSyntax ins && ins.Identifier.Text == "DbContext"
            ),
            GetDbContextInfo
        ).WithComparer(DbContextInfo.Comparer);

        var combinedProviders = dbContextInfoProvider
            .Combine(context.ParseOptionsProvider.Select(static (opts, _) => opts.Language == "C#"))
            .Select(static (opts, _) => new
            {
                IsCSharp = opts.Right,
                DbContextInfo = opts.Left
            })
            .Where(x => x.DbContextInfo.EntityInfos.Value.Length > 0);

        context.RegisterSourceOutput(
            combinedProviders.Where(static x => x.IsCSharp).Select(static (x, _) => x.DbContextInfo),
            static (context, dbContextInfo) =>
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                var source = GenerateExtensionClass(dbContextInfo.ContextNamespace, dbContextInfo.ContextClassName, dbContextInfo.EntityInfos.Value);
                context.AddSource($"{dbContextInfo.ContextClassName}Extensions.g.cs", SourceText.From(source, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            combinedProviders.Where(static x => !x.IsCSharp).Select(static (x, _) => x.DbContextInfo),
            static (context, dbContextInfo) =>
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.NotSupportedProgrammingLanguage,
                    dbContextInfo.ContextLocation?.ToLocation()));
            });
    }

    private static DbContextInfo GetDbContextInfo(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var dbContextSymbol = (INamedTypeSymbol)context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken)!;
        return new DbContextInfo()
        {
            ContextClassName = dbContextSymbol.Name,
            ContextNamespace = dbContextSymbol.ContainingNamespace.ToDisplayString(),
            ContextLocation = LocationInfo.CreateFrom(context.Node),
            EntityInfos = dbContextSymbol
                .GetMembers()
                .OfType<IPropertySymbol>()
                .Where(static x =>
                    x.Type is INamedTypeSymbol nts &&
                    nts.Name == "DbSet" &&
                    nts.TypeArguments.Any(
                        static ta => ta.GetAttributes().Any(
                            static attr => attr?.AttributeClass?.Name == NpgsqlBulkAttributeName))
                )
                .Select(static x => (INamedTypeSymbol)((INamedTypeSymbol)x.Type).TypeArguments[0])
                .Select(x => GetPropertyToColumnMap(dbContextSymbol, x))
                .ToArray()
        };
    }

    private static DbEntityInfo GetPropertyToColumnMap(
        INamedTypeSymbol dbContextSymbol,
        INamedTypeSymbol entityTypeSymbol
    )
    {
        return new DbEntityInfo()
        {
            EntityClassName = entityTypeSymbol.Name,
            EntityNamespace = entityTypeSymbol.ContainingNamespace.ToDisplayString(),
            EntityTableName = entityTypeSymbol
                .GetAttributes()
                .First(static x => x.AttributeClass?.Name == "TableAttribute")
                .ConstructorArguments.First().Value?.ToString(),
            ColumnInfos = entityTypeSymbol
                .GetMembers()
                .OfType<IPropertySymbol>()
                .Where(static x => x.GetAttributes().All(static x => x.AttributeClass?.Name != "DatabaseGeneratedAttribute"))
                .Select(static x => new DbEntityColumnInfo
                {
                    PropertyName = x.Name,
                    ColumnName = x.GetAttributes()
                        .FirstOrDefault(static x => x.AttributeClass?.Name == "ColumnAttribute")
                        ?.ConstructorArguments.FirstOrDefault().Value?.ToString(),
                    PropertyType = x.Type.ToDisplayString()
                })
                .Where(static x => x.ColumnName != null)
                .ToArray()
        };
    }

    private static string GenerateExtensionClass(string contextNameSpace, string contextTypename, IEnumerable<DbEntityInfo> entityInfos) => $@"
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace {contextNameSpace}
{{
    // {DateTime.Now}

    public static class {contextTypename}Extensions
    {{
        {GenerateWriterMethods(contextTypename, entityInfos)}
    }}
}}";

    private static string GenerateWriterMethods(string contextTypename, IEnumerable<DbEntityInfo> entityInfos) => string.Join("\n", entityInfos.Select(entityInfo => $@"
        public static async Task BulkInsert{entityInfo.EntityClassName}Async(this {contextTypename} dbContext, IEnumerable<{entityInfo.EntityClassName}> entities, CancellationToken cancellationToken = default)
        {{
            var conn = (NpgsqlConnection)dbContext.Database.GetDbConnection();
            var wasOpened = conn.State == System.Data.ConnectionState.Open;
            if (!wasOpened)
                await conn.OpenAsync(cancellationToken);

            try 
            {{
                using var writer = conn.BeginBinaryImport(""COPY {entityInfo.EntityTableName} ({string.Join(", ", entityInfo.ColumnInfos.Value.Select(static p => p.ColumnName))}) FROM STDIN (FORMAT BINARY)"");
                foreach (var entity in entities)
                {{
                    await writer.StartRowAsync(cancellationToken);
{string.Join("\n", entityInfo.ColumnInfos.Value.Select(static p => $@"
                    await writer.WriteAsync<{p.PropertyType}>(entity.{p.PropertyName}, cancellationToken);".Trim(['\r', '\n'])))}
                }}

                await writer.CompleteAsync(cancellationToken);
            }}
            finally
            {{
                if (!wasOpened)
                    await conn.CloseAsync();
            }}
        }}
"));
}

