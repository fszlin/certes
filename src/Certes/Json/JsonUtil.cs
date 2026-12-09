using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Certes.Acme;
using Certes.Acme.Resource;
using Certes.Jws;

namespace Certes.Json
{
    /// <summary>
    /// Helper methods for JSON serialization using System.Text.Json.
    /// </summary>
    public static class JsonUtil
    {
        private static JsonSerializerOptions defaultOptions;

        /// <summary>
        /// Creates the <see cref="JsonSerializerOptions"/> used for ACME entity serialization.
        /// </summary>
        /// <returns>The JSON serializer options.</returns>
        public static JsonSerializerOptions CreateSettings()
        {
            if (defaultOptions != null)
            {
                return defaultOptions;
            }

            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                TypeInfoResolver = JsonSerializer.IsReflectionEnabledByDefault
                                   ? JsonTypeInfoResolver.Combine(InternalJsonSerializerContext.Default, new DefaultJsonTypeInfoResolver())
                                   : InternalJsonSerializerContext.Default,
                WriteIndented = false,
                Converters = {
                    new EnumMemberStringEnumConverter(JsonNamingPolicy.CamelCase)
                }
            };

            defaultOptions = options;
            return options;
        }

        /// <summary>
        /// Custom enum converter that respects [EnumMember(Value = "...")] attributes.
        /// </summary>
        private class EnumMemberStringEnumConverter : JsonConverterFactory
        {
            private readonly JsonNamingPolicy namingPolicy;
            private readonly ConcurrentDictionary<Type, JsonConverter> converters = new();
            private readonly Dictionary<Type, JsonConverter> staticConverters;

            public EnumMemberStringEnumConverter(JsonNamingPolicy namingPolicy = null)
            {
                this.namingPolicy = namingPolicy;
                staticConverters = new();

                AddEnumValueConverter<AccountStatus>(namingPolicy);
                AddEnumValueConverter<AuthorizationStatus>(namingPolicy);
                AddEnumValueConverter<ChallengeStatus>(namingPolicy);
                AddEnumValueConverter<IdentifierType>(namingPolicy);
                AddEnumValueConverter<OrderStatus>(namingPolicy);
                AddEnumValueConverter<RevocationReason>(namingPolicy);
                AddEnumValueConverter<KeyAlgorithm>(namingPolicy);
                AddEnumValueConverter<System.Net.HttpStatusCode>(namingPolicy);

                void AddEnumValueConverter<T>(JsonNamingPolicy namingPolicy) where T : struct, Enum
                {
                    staticConverters.Add(typeof(T), new EnumMemberStringEnumValueConverter<T>(namingPolicy));
                }
            }

            public override bool CanConvert(Type typeToConvert)
            {
                return typeToConvert.IsEnum;
            }

            public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
            {
                return staticConverters.TryGetValue(typeToConvert, out var converter)
                       ? converter
                       : converters.GetOrAdd(typeToConvert, type =>
                    (JsonConverter)Activator.CreateInstance(
                        typeof(EnumMemberStringEnumValueConverter<>).MakeGenericType(type),
                        namingPolicy));
            }
        }

        /// <summary>
        /// Generic enum converter that respects [EnumMember] values.
        /// </summary>
        private class EnumMemberStringEnumValueConverter<
#if NET8_0_OR_GREATER
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
#endif
        T> : JsonConverter<T>
            where T : struct, Enum
        {
            private readonly Dictionary<T, string> enumToString = new();
            private readonly Dictionary<string, T> stringToEnum = new(StringComparer.OrdinalIgnoreCase);
            private bool hasEnumMemberMappings;

            public EnumMemberStringEnumValueConverter(JsonNamingPolicy namingPolicy)
            {
                foreach (var field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (Enum.TryParse<T>(field.Name, out var enumValue))
                    {
                        var enumMember = field.GetCustomAttribute<EnumMemberAttribute>();
                        var stringValue = enumMember?.Value;

                        if (!string.IsNullOrEmpty(stringValue))
                        {
                            hasEnumMemberMappings = true;
                            enumToString[enumValue] = stringValue;
                            stringToEnum[stringValue] = enumValue;
                        }
                    }
                }
            }

            public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.String:
                        var stringValue = reader.GetString();

                        if (!hasEnumMemberMappings && Enum.TryParse<T>(stringValue, true, out var nameValue))
                        {
                            return nameValue;
                        }

                        if (stringToEnum.TryGetValue(stringValue, out var value))
                        {
                            return value;
                        }

                        throw new JsonException($"Value '{stringValue}' is not valid for enum type '{typeof(T).Name}'.");

                    case JsonTokenType.Number:
                        // Handle numeric enums (e.g., HttpStatusCode from System.Net)
                        if (reader.TryGetInt32(out var intValue))
                        {
                            if (Enum.TryParse<T>(intValue.ToString(), out var numericValue))
                            {
                                return numericValue;
                            }
                        }

                        throw new JsonException($"Numeric value is not valid for enum type '{typeof(T).Name}'.");

                    default:
                        throw new JsonException($"Unexpected token {reader.TokenType} when parsing enum.");
                }
            }

            public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
            {
                if (!hasEnumMemberMappings)
                {
                    writer.WriteNumberValue(Convert.ToInt32(value));
                }
                else if (enumToString.TryGetValue(value, out var stringValue))
                {
                    writer.WriteStringValue(stringValue);
                }
                else
                {
                    writer.WriteStringValue(value.ToString());
                }
            }
        }
    }

    [JsonSerializable(typeof(object))]
    [JsonSerializable(typeof(AcmeError))]
    [JsonSerializable(typeof(JsonWebKey))]
    [JsonSerializable(typeof(JwsPayload))]
    [JsonSerializable(typeof(EcJsonWebKey))]
    [JsonSerializable(typeof(RsaJsonWebKey))]
    [JsonSerializable(typeof(JwsKeyChange))]
    [JsonSerializable(typeof(JwsProtectedHeader))]
    [JsonSerializable(typeof(Account))]
    [JsonSerializable(typeof(Account.Payload))]
    [JsonSerializable(typeof(Account.AccountHeader))]
    [JsonSerializable(typeof(Authorization))]
    [JsonSerializable(typeof(CertificateRevocation))]
    [JsonSerializable(typeof(Challenge))]
    [JsonSerializable(typeof(Directory))]
    [JsonSerializable(typeof(DirectoryMeta))]
    [JsonSerializable(typeof(Identifier))]
    [JsonSerializable(typeof(Order))]
    [JsonSerializable(typeof(Order.OrderPayload))]
    [JsonSerializable(typeof(OrderList))]
    [JsonSerializable(typeof(RenewalInfo))]
    [JsonSerializable(typeof(SuggestedWindow))]
    [JsonSerializable(typeof(JsonElement))]
    internal partial class InternalJsonSerializerContext : JsonSerializerContext
    { }
}
