using System;
using System.Text;
using System.Text.Json;
using Certes.Json;
using System.Text.Json.Serialization;

namespace Certes.Jws
{
    /// <summary>
    /// Represents an signer for JSON Web Signature.
    /// </summary>
    internal class JwsSigner
    {
        private readonly IKey keyPair;

        /// <summary>
        /// Initializes a new instance of the <see cref="JwsSigner"/> class.
        /// </summary>
        /// <param name="keyPair">The keyPair.</param>
        public JwsSigner(IKey keyPair)
        {
            this.keyPair = keyPair;
        }

        /// <summary>
        /// Signs the specified payload.
        /// </summary>
        /// <param name="payload">The payload.</param>
        /// <param name="nonce">The nonce.</param>
        /// <returns>The signed payload.</returns>
        public JwsPayload Sign(object payload, string nonce)
            => Sign(payload, null, null, nonce);

        /// <summary>
        /// Encodes this instance.
        /// </summary>
        /// <param name="payload">The payload.</param>
        /// <param name="keyId">The key identifier.</param>
        /// <param name="url">The URL.</param>
        /// <param name="nonce">The nonce.</param>
        /// <returns>The signed payload.</returns>
        public JwsPayload Sign(
            object payload,
            Uri keyId = null,
            Uri url = null,
            string nonce = null)
        {
            var jsonSettings = JsonUtil.CreateSettings();
            var jwkElement = JsonSerializer.Deserialize<JsonElement>(
                JsonSerializer.Serialize(
                    keyPair.JsonWebKey,
                    keyPair.JsonWebKey.GetType(),
                    jsonSettings), jsonSettings);

            var protectedHeader = (keyId) == null ?
                new JwsProtectedHeader
                {
                    Alg = keyPair.Algorithm.ToJwsAlgorithm(),
                    Jwk = jwkElement,
                    Nonce = nonce,
                    Url = url,
                } :
                new JwsProtectedHeader
                {
                    Alg = keyPair.Algorithm.ToJwsAlgorithm(),
                    Kid = keyId,
                    Nonce = nonce,
                    Url = url,
                };

            var entityJson = payload == null ?
                "" :
                JsonSerializer.Serialize(payload, jsonSettings);
            var protectedHeaderJson = JsonSerializer.Serialize(protectedHeader, jsonSettings);

            var payloadEncoded = JwsConvert.ToBase64String(Encoding.UTF8.GetBytes(entityJson));
            var protectedHeaderEncoded = JwsConvert.ToBase64String(Encoding.UTF8.GetBytes(protectedHeaderJson));

            var signature = $"{protectedHeaderEncoded}.{payloadEncoded}";
            var signatureBytes = Encoding.UTF8.GetBytes(signature);
            var signedSignatureBytes = keyPair.GetSigner().SignData(signatureBytes);
            var signedSignatureEncoded = JwsConvert.ToBase64String(signedSignatureBytes);

            var body = new JwsPayload
            {
                Protected = protectedHeaderEncoded,
                Payload = payloadEncoded,
                Signature = signedSignatureEncoded
            };

            return body;
        }
    }
}
