namespace SourceGenDemo.Generators.Models
{
    internal record struct DbEntityColumnInfo(
        string PropertyName,
        string? ColumnName,
        string PropertyType
    );
}
