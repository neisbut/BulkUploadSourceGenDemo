using Microsoft.EntityFrameworkCore;

namespace SourceGenDemo.Model.Database
{
    public class DemoContext : DbContext
    {
        public DbSet<User>? Entities { get; set; }

        public DemoContext(DbContextOptions options) : base(options)
        {

        }
    }
}
