using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Certes.Jws;

internal class JwsProtectedHeader
{
    [JsonPropertyName("alg")]
    public string Alg { get; set; }

    [JsonPropertyName("kid")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Uri Kid { get; set; }

    [JsonPropertyName("jwk")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Jwk { get; set; }

    [JsonPropertyName("nonce")]
    public string Nonce { get; set; }

    [JsonPropertyName("url")]
    public Uri Url { get; set; }
}
