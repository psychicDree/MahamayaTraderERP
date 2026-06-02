using System.Text.Json;
using System.Text.Json.Serialization;

namespace MahamayaTraderERP.Application.Synchronization;

/// <summary>
/// The single, shared JSON configuration used to (de)serialize entity payloads
/// carried in <see cref="ChangeEnvelope.PayloadJson"/>. Client and server must use
/// identical settings so payloads round-trip faithfully.
/// </summary>
public static class SyncJson
{
    /// <summary>The serializer options used for all sync payloads.</summary>
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = null,
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Serializes a value to a sync payload string.</summary>
    public static string Serialize(object value) => JsonSerializer.Serialize(value, Options);

    /// <summary>Deserializes a sync payload string into the given type.</summary>
    public static object? Deserialize(string json, Type type) => JsonSerializer.Deserialize(json, type, Options);
}
