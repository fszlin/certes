using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading;
using Certes.Acme.Resource;
using Certes.Json;
using Certes.Jws;

namespace Certes.Acme
{
    /// <summary>
    /// Represents the context for ACME account operations.
    /// </summary>
    /// <seealso cref="Certes.Acme.IAccountContext" />
    internal class AccountContext : EntityContext<Account>, IAccountContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AccountContext" /> class.
        /// </summary>
        /// <param name="context">The context.</param>
        /// <param name="location">The location.</param>
        public AccountContext(IAcmeContext context, Uri location)
            : base(context, location)
        {
        }

        /// <summary>
        /// Deactivates the current account.
        /// </summary>
        /// <returns>
        /// The account deactivated.
        /// </returns>
        public async Task<Account> Deactivate(CancellationToken cancellationToken = default)
        {
            var payload = new Account { Status = AccountStatus.Deactivated };
            var resp = await Context.HttpClient.Post<Account>(Context, Location, payload, true, cancellationToken);
            return resp.Resource;
        }

        /// <summary>
        /// Gets the order list.
        /// </summary>
        /// <returns>
        /// The orders list.
        /// </returns>
        public async Task<IOrderListContext> Orders(CancellationToken cancellationToken = default)
        {
            var account = await Resource(cancellationToken);
            return new OrderListContext(Context, account.Orders);
        }

        /// <summary>
        /// Updates the current account.
        /// </summary>
        /// <param name="contact">The contact infomation.</param>
        /// <param name="agreeTermsOfService">Set to <c>true</c> to accept the terms of service.</param>
        /// <returns>
        /// The account.
        /// </returns>
        /// <param name="cancellationToken">Cancels this operation.</param>
        public async Task<Account> Update(IList<string> contact = null, bool agreeTermsOfService = false, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var location = (await Context.Account(cancellationToken)).Location;
            var account = new Account
            {
                Contact = contact
            };

            if (agreeTermsOfService)
            {
                account.TermsOfServiceAgreed = true;
            }

            var response = await Context.HttpClient.Post<Account>(Context, location, account, true, cancellationToken);
            return response.Resource;
        }

        /// <summary>
        /// Post to the new account endpoint.
        /// </summary>
        /// <param name="context">The ACME context.</param>
        /// <param name="body">The payload.</param>
        /// <param name="ensureSuccessStatusCode">if set to <c>true</c>, throw exception if the request failed.</param>
        /// <param name="eabKeyId">Optional key identifier, if using external account binding.</param>
        /// <param name="eabKey">Optional EAB key, if using external account binding.</param>
        /// <param name="eabKeyAlg">Optional EAB key algorithm, if using external account binding, defaults to HS256 if not specified</param>
        /// <returns>The ACME response.</returns>
        /// <param name="cancellationToken">Cancels this operation.</param>
        internal static async Task<AcmeHttpResponse<Account>> NewAccount(
            IAcmeContext context, Account body, bool ensureSuccessStatusCode,
            string eabKeyId, string eabKey, string eabKeyAlg, CancellationToken cancellationToken)
        {
            var endpoint = await context.GetResourceUri(d => d.NewAccount, false, cancellationToken);
            var jws = new JwsSigner(context.AccountKey);

            if (eabKeyId != null && eabKey != null)
            {
                var header = new Account.AccountHeader()
                {
                    Alg = eabKeyAlg?.ToUpper() ?? "HS256",
                    Kid = eabKeyId,
                    Url = endpoint
                };

                var headerJson = JsonSerializer.Serialize(header, JsonUtil.CreateSettings());
                var protectedHeaderBase64 = JwsConvert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(headerJson));

                var accountKeyJson = JsonSerializer.Serialize(
                    context.AccountKey.JsonWebKey,
                    context.AccountKey.JsonWebKey.GetType(),
                    JsonUtil.CreateSettings());

                var accountKeyBase64 = JwsConvert.ToBase64String(
                    System.Text.Encoding.UTF8.GetBytes(accountKeyJson));

                var signingBytes = System.Text.Encoding.ASCII.GetBytes($"{protectedHeaderBase64}.{accountKeyBase64}");

                // eab signature is the hash of the header and account key, using the eab key
                byte[] signatureHash;

                switch (header.Alg)
                {
                    case "HS512":
                        using (var hs512 = new HMACSHA512(JwsConvert.FromBase64String(eabKey))) signatureHash = hs512.ComputeHash(signingBytes);
                        break;
                    case "HS384":
                        using (var hs384 = new HMACSHA384(JwsConvert.FromBase64String(eabKey))) signatureHash = hs384.ComputeHash(signingBytes);
                        break;
                    default:
                        using (var hs256 = new HMACSHA256(JwsConvert.FromBase64String(eabKey))) signatureHash = hs256.ComputeHash(signingBytes);
                        break;
                }

                var signatureBase64 = JwsConvert.ToBase64String(signatureHash);

                body.ExternalAccountBinding = new JwsPayload
                {
                    Protected = protectedHeaderBase64,
                    Payload = accountKeyBase64,
                    Signature = signatureBase64
                };
            }

            return await context.HttpClient.Post<Account>(jws, endpoint, body, ensureSuccessStatusCode, 1, cancellationToken);
        }
    }
}
