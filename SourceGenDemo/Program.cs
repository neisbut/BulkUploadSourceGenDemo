using Microsoft.EntityFrameworkCore;
using SourceGenDemo.Model.Database;

namespace SourceGenDemo
{
    internal partial class Program
    {
        static void Main()
        {
            var dbOptsBuilder = new DbContextOptionsBuilder<DemoContext>();
            dbOptsBuilder.UseNpgsql("CS!");
            var context = new DemoContext(dbOptsBuilder.Options);

            context.Database.EnsureCreated();
            context.Database.Migrate();

            context.BulkInsertUserAsync(
                Enumerable.Range(0, 100000)
                .Select(static x => new User()
                {
                    UserName = $"User_{x}",
                    Age = x,
                    SomeMetric = x % 2 == 0 ? 1 : null
                })).Wait();

            Console.WriteLine("Uploaded users!");
        }
    }
}
