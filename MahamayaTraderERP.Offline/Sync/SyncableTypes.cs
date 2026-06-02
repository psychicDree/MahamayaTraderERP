using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>
/// The set of entity types that participate in synchronization, with a lookup
/// from their simple type name (as carried in <see cref="ChangeEnvelope"/>) to the
/// CLR type.
/// </summary>
public static class SyncableTypes
{
    /// <summary>The auditable entity types that are synchronized between devices.</summary>
    public static readonly IReadOnlyList<Type> All = new[]
    {
        typeof(ProductCategory),
        typeof(Brand),
        typeof(Product)
    };

    private static readonly IReadOnlyDictionary<string, Type> ByName =
        All.ToDictionary(t => t.Name, t => t, StringComparer.Ordinal);

    /// <summary>Resolves the CLR type for a sync entity-type name, or <c>null</c> if unknown.</summary>
    public static Type? Resolve(string entityType) =>
        ByName.TryGetValue(entityType, out Type? type) ? type : null;

    /// <summary>Determines whether the given CLR type participates in synchronization.</summary>
    public static bool IsSyncable(Type type) =>
        typeof(AuditableEntity).IsAssignableFrom(type) && ByName.ContainsKey(type.Name);
}
