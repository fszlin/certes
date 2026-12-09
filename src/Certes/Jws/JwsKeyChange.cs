using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Certes.Jws;

internal class JwsKeyChange
{
    [JsonPropertyName("account")]
    public Uri Account { get; set; }

    [JsonPropertyName("oldKey")]
    public JsonElement OldKey { get; set; }
}
