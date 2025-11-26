
namespace SourceGenDemo.Generators.Models
{
    internal record struct DbContextInfo(
        string ContextClassName,
        string ContextNamespace,
        LocationInfo? ContextLocation,
        EquatableArrayWrapper<DbEntityInfo> EntityInfos
    )
    {
        internal class DbContextInfoComparer : IEqualityComparer<DbContextInfo>
        {
            public bool Equals(DbContextInfo x, DbContextInfo y)
            {
                return x.ContextClassName == y.ContextClassName &&
                    x.ContextNamespace == y.ContextNamespace &&
                    x.EntityInfos == y.EntityInfos;
            }

            public int GetHashCode(DbContextInfo obj)
            {
                var hash = obj.ContextClassName?.GetHashCode() ?? 0;
                hash = hash * 31 + obj.ContextNamespace?.GetHashCode() ?? 0;
                hash = hash * 31 + obj.EntityInfos.GetHashCode();
                return hash;
            }
        }

        internal static DbContextInfoComparer Comparer = new();
    }
}
