namespace SourceGenDemo.Generators.Models
{
    internal record struct DbEntityInfo(
        string EntityClassName,
        string EntityNamespace,
        string? EntityTableName,
        EquatableArrayWrapper<DbEntityColumnInfo> ColumnInfos
    );
}
