using System.Text;
using System.Text.Json;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary>Minimal, dependency-free reader for claims in a JWT payload.</summary>
public static class JwtClaims
{
    /// <summary>Reads a string claim from a JWT, or <c>null</c> if absent or unparseable.</summary>
    public static string? Read(string jwt, string claim)
    {
        try
        {
            string[] parts = jwt.Split('.');
            if (parts.Length < 2)
            {
                return null;
            }

            string json = Base64UrlDecode(parts[1]);
            using JsonDocument doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty(claim, out JsonElement value) ? value.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    private static string Base64UrlDecode(string value)
    {
        string s = value.Replace('-', '+').Replace('_', '/');
        s += (s.Length % 4) switch { 2 => "==", 3 => "=", _ => string.Empty };
        return Encoding.UTF8.GetString(Convert.FromBase64String(s));
    }
}
