using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SourceGenDemo.Generators;

namespace SourceGenDemo.Model.Database
{
    [Table("users")]
    [NpgsqlBulkEntity]
    public partial class User
    {
        [Key]
        [Column("user_id")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [Column("username")]
        public required string UserName { get; set; }

        [Required]
        [Column("age")]
        public required int Age { get; set; }

        [Column("metric")]
        public int? SomeMetric { get; set; }
    }
}
