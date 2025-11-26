using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.EntityFrameworkCore;
using SourceGenDemo.Generators;
using System.ComponentModel.DataAnnotations.Schema;

namespace SourceGenDemo.Tests
{
    public class NpgsqlBulkWriterGeneratorTest
    {
        const string TestSourceCode = @"
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SourceGenDemo.Generators;
using Microsoft.EntityFrameworkCore;

namespace Test
{
    public class DemoContext : DbContext
    {
        public DbSet<Entity> Entities { get; set; }
    }

    [TableAttribute(""table"")]
    [NpgsqlBulkEntity]
    public class Entity
    {
        [Key]
        [Column(""id"")]
        public int Id { get; set; }
    }
}
";

        [Fact]
        public void CodeGenerationTest()
        {
            // This will cause .Net to load this types as they needed for CSharpCompilation
            var t = typeof(DbContext);
            var t2 = typeof(TableAttribute);

            SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(TestSourceCode);

            var references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic)
                .OrderBy(x => x.Location)
                .Select(assembly => MetadataReference.CreateFromFile(assembly.Location))
                .Cast<MetadataReference>();

            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName: "Tests",
                references: references,
                syntaxTrees: [syntaxTree]);

            var generator = new NpgsqlBulkWriterGenerator();

            GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

            driver = driver.RunGeneratorsAndUpdateCompilation(
                compilation, out var outputCompilation, out var diagnostics);

            var result = outputCompilation.SyntaxTrees.First(x => x.FilePath.Contains("DemoContext")).ToString();

            Assert.NotNull(result);
        }
    }
}
