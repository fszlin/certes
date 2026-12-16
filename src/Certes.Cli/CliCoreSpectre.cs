using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Help;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;
using AnyCli.SpectreConsole;
using Certes.Acme;
using Certes.Acme.Resource;
using Certes.Cli.Settings;
using Certes.Json;
using Certes.Pkcs;
using NLog;
using Spectre.Console;

namespace Certes.Cli
{
    /// <summary>
    /// AnyCLI-based CLI implementation.
    /// AnyCLI handles command parsing and dispatch.
    /// </summary>
    internal class CliCoreSpectre
    {
        private readonly ILogger consoleLogger = LogManager.GetLogger(nameof(CliCoreSpectre));
        private static readonly JsonSerializerOptions jsonSerializerSettings = JsonUtil.CreateSettings();
        private static readonly SpectreErrorOptions ErrorOptions = new();
        private readonly IUserSettings userSettings;
        private readonly AcmeContextFactory contextFactory;
        private readonly IFileUtil fileUtil;
        private readonly IEnvironmentVariables environmentVariables;

        public CliCoreSpectre(
            IUserSettings userSettings,
            AcmeContextFactory contextFactory,
            IFileUtil fileUtil,
            IEnvironmentVariables environmentVariables)
        {
            this.userSettings = userSettings;
            this.contextFactory = contextFactory;
            this.fileUtil = fileUtil;
            this.environmentVariables = environmentVariables;
        }

        /// <summary>
        /// Runs the CLI using AnyCLI for parsing and dispatch.
        /// </summary>
        public async Task<bool> Run(string[] args, CancellationToken cancellationToken = default)
            => await RunWithExitCode(args, cancellationToken) == CertesCliExitCode.Success;

        internal async Task<CertesCliExitCode> RunWithExitCode(string[] args, CancellationToken cancellationToken = default)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var app = BuildApp();
                return (CertesCliExitCode)await app.RunAsync(args, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                consoleLogger.Info("Operation cancelled.");
                return CertesCliExitCode.Cancelled;
            }
            catch (Exception ex)
            {
                consoleLogger.Error(ex.Message);
                consoleLogger.Debug(ex);
                return CertesCliExitCode.OperationError;
            }
        }

        private ConsoleApp BuildApp()
        {
            var services = new CliServiceProvider();
            services.Add(new ServerSetCommand(this));
            services.Add(new ServerShowCommand(this));
            services.Add(new AccountNewCommand(this));
            services.Add(new AccountSetCommand(this));
            services.Add(new AccountShowCommand(this));
            services.Add(new AccountUpdateCommand(this));
            services.Add(new OrderNewCommand(this));
            services.Add(new OrderListCommand(this));
            services.Add(new OrderShowCommand(this));
            services.Add(new OrderAuthzCommand(this));
            services.Add(new OrderValidateCommand(this));
            services.Add(new OrderFinalizeCommand(this));
            services.Add(new CertificatePemCommand(this));
            services.Add(new CertificateRenewalInfoCommand(this));
            services.Add(new CertificatePfxCommand(this));

            return ConsoleAppBuilder.Create()
                .WithName("certes")
                .UseServiceProvider(services)
                .ConfigureSpectreConsole(new SpectreConsoleOptions())
                .ConfigureHelp(help => help.UseSpectreHelpRenderer())
                .ConfigureErrorHandling(errors => errors
                    .UseSpectreErrorWriter(ErrorOptions)
                    .UseExitCode(CertesCliExitCode.UsageError))
                .ConfigureCommands<CertesCliExitCode>(commands =>
                {
                    commands.AddGroup("server", Strings.HelpCommandServer, server =>
                    {
                        server.AddAsyncCommand<ServerSetCommand, ServerSetSettings>(
                            "set", Strings.HelpCommandServerSet);
                        server.AddAsyncCommand<ServerShowCommand, ServerShowSettings>(
                            "show", Strings.HelpCommandServerShow);
                    });

                    commands.AddGroup("account", Strings.HelpCommandAccount, account =>
                    {
                        account.AddAsyncCommand<AccountNewCommand, AccountNewSettings>(
                            "new", Strings.HelpCommandAccountNew);
                        account.AddAsyncCommand<AccountSetCommand, AccountSetSettings>(
                            "set", Strings.HelpCommandAccountSet);
                        account.AddAsyncCommand<AccountShowCommand, AccountShowSettings>(
                            "show", Strings.HelpCommandAccountShow);
                        account.AddAsyncCommand<AccountUpdateCommand, AccountUpdateSettings>(
                            "update", Strings.HelpCommandAccountUpdate);
                    });

                    commands.AddGroup("order", Strings.HelpCommandOrder, order =>
                    {
                        order.AddAsyncCommand<OrderNewCommand, OrderNewSettings>(
                            "new", Strings.HelpCommandOrderNew);
                        order.AddAsyncCommand<OrderListCommand, OrderListSettings>(
                            "list", Strings.HelpCommandOrderList);
                        order.AddAsyncCommand<OrderShowCommand, OrderShowSettings>(
                            "show", Strings.HelpCommandOrderShow);
                        order.AddAsyncCommand<OrderAuthzCommand, OrderAuthzSettings>(
                            "authz", Strings.HelpCommandOrderAuthz);
                        order.AddAsyncCommand<OrderValidateCommand, OrderValidateSettings>(
                            "validate", Strings.HelpCommandOrderValidate);
                        order.AddAsyncCommand<OrderFinalizeCommand, OrderFinalizeSettings>(
                            "finalize", Strings.HelpCommandOrderFinalize);
                    });

                    commands.AddGroup("cert", Strings.HelpCommandCertificate, certificate =>
                    {
                        certificate.AddAsyncCommand<CertificatePemCommand, CertificatePemSettings>(
                            "pem", Strings.HelpCommandCertificatePem);
                        certificate.AddAsyncCommand<CertificateRenewalInfoCommand, CertificateRenewalInfoSettings>(
                            "renewal-info", Strings.HelpCommandCertificateRenewalInfo);
                        certificate.AddAsyncCommand<CertificatePfxCommand, CertificatePfxSettings>(
                            "pfx", Strings.HelpCommandCertificatePfx);
                    });
                })
                .Build();
        }

        internal async Task<CertesCliExitCode> ServerSetAsync(CommandContext context, ServerSetSettings settings, CancellationToken cancellationToken)
        {
            var ctx = contextFactory.Invoke(settings.NewServer, null);
            consoleLogger.Debug("Loading directory from '{0}'", settings.NewServer);
            var directory = await ctx.GetDirectory(cancellationToken);
            await userSettings.SetDefaultServer(settings.NewServer, cancellationToken);

            WriteJson(context, new
            {
                location = settings.NewServer,
                resource = directory,
            });

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> ServerShowAsync(CommandContext context, ServerShowSettings settings, CancellationToken cancellationToken)
        {
            var serverUri = settings.Server ?? await userSettings.GetDefaultServer(cancellationToken);
            var ctx = contextFactory.Invoke(serverUri, null);
            consoleLogger.Debug("Loading directory from '{0}'", serverUri);
            var directory = await ctx.GetDirectory(cancellationToken);

            WriteJson(context, new
            {
                location = serverUri,
                resource = directory,
            });

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> AccountNewAsync(CommandContext context, AccountNewSettings settings, CancellationToken cancellationToken)
        {
            var account = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath);
            var key = account.Key ?? KeyFactory.NewKey(KeyAlgorithm.ES256);

            if (!string.IsNullOrWhiteSpace(settings.OutPath))
            {
                // Persist before sending: cancellation in flight cannot tell
                // us whether the CA accepted the new account.
                cancellationToken.ThrowIfCancellationRequested();
                await fileUtil.WriteAllText(settings.OutPath, key.ToPem(), cancellationToken);
            }
            cancellationToken.ThrowIfCancellationRequested();
            consoleLogger.Debug("Creating new account on '{0}'.", account.Server);
            var acme = contextFactory.Invoke(account.Server, key);
            var acctCtx = await acme.NewAccount(settings.Email, true, cancellationToken: cancellationToken);

            // Once the CA accepted the account, persist its key even if
            // cancellation raced with the response. Do not lose credentials.

            if (string.IsNullOrWhiteSpace(settings.OutPath))
            {
                consoleLogger.Debug("Saving new account key to user settings.");
                await userSettings.SetAccountKey(account.Server, key, CancellationToken.None);
            }

            await WriteCreatedResource(context, acctCtx, cancellationToken);

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> AccountSetAsync(CommandContext context, AccountSetSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, required: true);

            consoleLogger.Debug("Setting account for '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, key);
            var acctCtx = await acme.Account(cancellationToken);
            await userSettings.SetAccountKey(serverUri, key, cancellationToken);

            WriteJson(context, new
            {
                location = acctCtx.Location,
                resource = await acctCtx.Resource(cancellationToken),
            });

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> AccountShowAsync(CommandContext context, AccountShowSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true, required: true);

            consoleLogger.Debug("Loading account from '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, key);
            var acctCtx = await acme.Account(cancellationToken);

            WriteJson(context, new
            {
                location = acctCtx.Location,
                resource = await acctCtx.Resource(cancellationToken),
            });

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> AccountUpdateAsync(CommandContext context, AccountUpdateSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true, required: true);

            consoleLogger.Debug("Updating account on '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, key);
            var acctCtx = await acme.Account(cancellationToken);
            var account = await acctCtx.Update(new[] { $"mailto://{settings.Email}" }, true, cancellationToken);

            WriteJson(context, new
            {
                location = acctCtx.Location,
                resource = account,
            });

            return CertesCliExitCode.Success;
        }

        private async Task<(Uri Server, IKey Key)> ReadAccountKey(
            Uri server,
            CancellationToken cancellationToken,
            string keyPath = null,
            bool fallbackToSettings = false,
            bool required = false)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var serverUri = server ?? await userSettings.GetDefaultServer(cancellationToken);

            if (!string.IsNullOrWhiteSpace(keyPath))
            {
                consoleLogger.Debug("Load account key form '{0}'.", keyPath);
                var pem = await fileUtil.ReadAllText(keyPath, cancellationToken);
                return (serverUri, KeyFactory.FromPem(pem));
            }

            var key = fallbackToSettings
                ? await userSettings.GetAccountKey(serverUri, cancellationToken)
                : null;

            if (required && key == null)
            {
                throw new CertesCliException(string.Format(Strings.ErrorNoAccountKey, serverUri));
            }

            return (serverUri, key);
        }

        // Orders created from plain strings may contain IP identifiers (RFC 8738), so fall back
        // to an IP lookup, which matches by address, when no DNS authorization matches.
        private static async Task<IAuthorizationContext> FindAuthorization(IOrderContext orderCtx, string value, CancellationToken cancellationToken)
            => await orderCtx.Authorization(value, cancellationToken: cancellationToken)
                ?? await orderCtx.Authorization(value, IdentifierType.Ip, cancellationToken)
                ?? throw new CertesCliException(string.Format(Strings.ErrorIdentifierNotAvailable, value));

        private static string ParseChallengeType(string value)
            => value?.ToLowerInvariant() switch
            {
                "dns" or "dns-01" => ChallengeTypes.Dns01,
                "http" or "http-01" => ChallengeTypes.Http01,
                "tls-alpn" or "tls-alpn-01" => ChallengeTypes.TlsAlpn01,
                _ => throw new CertesCliException(string.Format(Strings.ErrorInvalidChallengeType, value)),
            };

        internal async Task<CertesCliExitCode> OrderNewAsync(CommandContext context, OrderNewSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Profile != null && string.IsNullOrWhiteSpace(settings.Profile))
            {
                WriteUsageError(context, "Option '--profile' requires a non-empty value.");
                return CertesCliExitCode.UsageError;
            }

            if (settings.Replaces != null && string.IsNullOrWhiteSpace(settings.Replaces))
            {
                WriteUsageError(context, "Option '--replaces' requires a non-empty value.");
                return CertesCliExitCode.UsageError;
            }

            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true);
            consoleLogger.Debug("Creating order from '{0}'.", serverUri);

            var acme = contextFactory.Invoke(serverUri, key);
            // Empty values are rejected above, so null means "not supplied".
            var orderCtx =
                settings.Profile != null
                    ? await acme.NewOrderWithProfile(settings.Domains, settings.Profile, replacedCertificateId: settings.Replaces, cancellationToken: cancellationToken)
                : settings.Replaces != null
                    ? await acme.NewReplacementOrder(settings.Domains, settings.Replaces, cancellationToken: cancellationToken)
                : await acme.NewOrder(settings.Domains, cancellationToken: cancellationToken);

            await WriteCreatedResource(context, orderCtx, cancellationToken);

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> OrderListAsync(CommandContext context, OrderListSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true);
            consoleLogger.Debug("Loading orders from '{0}'.", serverUri);

            var acme = contextFactory.Invoke(serverUri, key);
            var acctCtx = await acme.Account(cancellationToken);
            var orderListCtx = await acctCtx.Orders(cancellationToken);
            var orderList = new List<object>();

            foreach (var orderCtx in await orderListCtx.Orders(cancellationToken))
            {
                orderList.Add(new
                {
                    location = orderCtx.Location,
                    resource = await orderCtx.Resource(cancellationToken),
                });
            }

            WriteJson(context, orderList);
            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> OrderShowAsync(CommandContext context, OrderShowSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true);
            consoleLogger.Debug("Loading order from '{0}'.", serverUri);

            var acme = contextFactory.Invoke(serverUri, key);
            var orderCtx = acme.Order(settings.OrderId);

            WriteJson(context, new
            {
                location = orderCtx.Location,
                resource = await orderCtx.Resource(cancellationToken),
            });

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> OrderAuthzAsync(CommandContext context, OrderAuthzSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true);
            var type = ParseChallengeType(settings.ChallengeType);

            consoleLogger.Debug("Loading authz from '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, key);
            var orderCtx = acme.Order(settings.OrderId);
            var authzCtx = await FindAuthorization(orderCtx, settings.Domain, cancellationToken);
            var challengeCtx = await authzCtx.Challenge(type, cancellationToken)
                ?? throw new CertesCliException(string.Format(Strings.ErrorChallengeNotAvailable, type));

            var challenge = await challengeCtx.Resource(cancellationToken);
            if (string.Equals(type, ChallengeTypes.Dns01, StringComparison.OrdinalIgnoreCase))
            {
                WriteJson(context, new
                {
                    location = challengeCtx.Location,
                    dnsTxt = key.DnsTxt(challenge.Token),
                    resource = challenge,
                });
            }
            else if (string.Equals(type, ChallengeTypes.TlsAlpn01, StringComparison.OrdinalIgnoreCase))
            {
                // RFC 8737: serve a self-signed certificate carrying the SHA-256 digest of keyAuthz
                // in the critical acmeIdentifier extension, over ALPN protocol "acme-tls/1".
                WriteJson(context, new
                {
                    location = challengeCtx.Location,
                    keyAuthz = challengeCtx.KeyAuthz,
                    resource = challenge,
                });
            }
            else
            {
                WriteJson(context, new
                {
                    location = challengeCtx.Location,
                    challengeFile = $".well-known/acme-challenge/{challenge.Token}",
                    challengeTxt = $"{challenge.Token}.{key.Thumbprint()}",
                    resource = challenge,
                    keyAuthz = challengeCtx.KeyAuthz,
                });
            }

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> OrderValidateAsync(CommandContext context, OrderValidateSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true);
            var type = ParseChallengeType(settings.ChallengeType);

            consoleLogger.Debug("Validating authz on '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, key);
            var orderCtx = acme.Order(settings.OrderId);
            var authzCtx = await FindAuthorization(orderCtx, settings.Domain, cancellationToken);
            var challengeCtx = await authzCtx.Challenge(type, cancellationToken)
                ?? throw new CertesCliException(string.Format(Strings.ErrorChallengeNotAvailable, settings.ChallengeType));

            consoleLogger.Debug("Validating challenge '{0}'.", challengeCtx.Location);
            var challenge = await challengeCtx.Validate(cancellationToken);

            WriteJson(context, new
            {
                location = challengeCtx.Location,
                resource = challenge,
            });

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> OrderFinalizeAsync(CommandContext context, OrderFinalizeSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(settings.Server, cancellationToken, settings.KeyPath, fallbackToSettings: true);
            var providedKey = await ReadKey(settings.PrivateKey, "CERTES_CERT_KEY", cancellationToken);
            var certificateKey = providedKey ?? KeyFactory.NewKey(settings.KeyAlgorithm);

            consoleLogger.Debug("Finalizing order from '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, key);
            var orderCtx = acme.Order(settings.OrderId);
            var csr = await orderCtx.CreateCsr(certificateKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(settings.Dn))
            {
                csr.AddName(settings.Dn);
            }

            var encodedCsr = csr.Generate();
            if (providedKey == null && !string.IsNullOrWhiteSpace(settings.OutPath))
            {
                // Keep the matching key even if the finalization response
                // is lost to cancellation after the CA accepted the CSR.
                cancellationToken.ThrowIfCancellationRequested();
                await fileUtil.WriteAllText(settings.OutPath, certificateKey.ToPem(), cancellationToken);
            }
            cancellationToken.ThrowIfCancellationRequested();
            var order = await orderCtx.Finalize(encodedCsr, cancellationToken);

            if (string.IsNullOrWhiteSpace(settings.OutPath) && providedKey == null)
            {
                WriteJson(context, new
                {
                    location = orderCtx.Location,
                    privateKey = certificateKey.ToDer(),
                    resource = order,
                });
            }
            else
            {
                WriteJson(context, new
                {
                    location = orderCtx.Location,
                    resource = order,
                });
            }

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> CertificatePemAsync(CommandContext context, CertificatePemSettings settings, CancellationToken cancellationToken)
        {
            var (location, cert) = await DownloadCertificate(settings.OrderId, settings.PreferredChain, settings.Server, settings.KeyPath, cancellationToken);

            if (string.IsNullOrWhiteSpace(settings.OutPath))
            {
                WriteJson(context, new
                {
                    location,
                    resource = new
                    {
                        certificate = cert.Certificate.ToDer(),
                        issuers = cert.Issuers.Select(i => i.ToDer()).ToArray(),
                    },
                });
            }
            else
            {
                consoleLogger.Debug("Saving certificate to '{0}'.", settings.OutPath);
                await fileUtil.WriteAllText(settings.OutPath, cert.ToPem(), cancellationToken);

                WriteJson(context, new
                {
                    location,
                });
            }

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> CertificateRenewalInfoAsync(CommandContext context, CertificateRenewalInfoSettings settings, CancellationToken cancellationToken)
        {
            var (serverUri, _) = await ReadAccountKey(settings.Server, cancellationToken);
            consoleLogger.Debug("Loading certificate from '{0}'.", settings.CertPath);
            var chain = new CertificateChain(await fileUtil.ReadAllText(settings.CertPath, cancellationToken));
            var certificateId = chain.GetRenewalInfoCertificateId();

            consoleLogger.Debug("Loading renewal information from '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, null);
            var info = await acme.GetRenewalInfo(certificateId, cancellationToken);

            WriteJson(context, new
            {
                certificateId,
                suggestedWindow = info.SuggestedWindow,
                explanationUrl = info.ExplanationUrl,
                retryAfterSeconds = info.RetryAfter?.TotalSeconds,
            });

            return CertesCliExitCode.Success;
        }

        internal async Task<CertesCliExitCode> CertificatePfxAsync(CommandContext context, CertificatePfxSettings settings, CancellationToken cancellationToken)
        {
            var (location, cert) = await DownloadCertificate(settings.OrderId, settings.PreferredChain, settings.Server, settings.KeyPath, cancellationToken);
            var privKey = await ReadKey(settings.PrivateKey, "CERTES_CERT_KEY", cancellationToken);
            if (privKey == null)
            {
                throw new CertesCliException(Strings.ErrorNoPrivateKey);
            }

            var pfxName = string.Format(CultureInfo.InvariantCulture, "[certes] {0:yyyyMMddhhmmss}", DateTime.UtcNow);
            if (!string.IsNullOrWhiteSpace(settings.FriendlyName))
            {
                pfxName = string.Concat(settings.FriendlyName, " ", pfxName);
            }

            var pfxBuilder = cert.ToPfx(privKey);
            if (settings.LegacyEncryption)
            {
                pfxBuilder.Encryption = PfxEncryption.Legacy;
            }

            if (!string.IsNullOrWhiteSpace(settings.Issuer))
            {
                var issuerPem = await fileUtil.ReadAllText(settings.Issuer, cancellationToken);
                pfxBuilder.AddIssuers(Encoding.UTF8.GetBytes(issuerPem));
            }

            var pfx = pfxBuilder.Build(pfxName, settings.Password);
            if (string.IsNullOrWhiteSpace(settings.OutPath))
            {
                WriteJson(context, new
                {
                    location,
                    pfx,
                });
            }
            else
            {
                consoleLogger.Debug("Saving certificate to '{0}'.", settings.OutPath);
                await fileUtil.WriteAllBytes(settings.OutPath, pfx, cancellationToken);

                WriteJson(context, new
                {
                    location,
                });
            }

            return CertesCliExitCode.Success;
        }

        private async Task<(Uri Location, CertificateChain Cert)> DownloadCertificate(Uri orderUri, string preferredChain, Uri server, string keyPath, CancellationToken cancellationToken)
        {
            var (serverUri, key) = await ReadAccountKey(server, cancellationToken, keyPath, fallbackToSettings: true, required: true);

            consoleLogger.Debug("Downloading certificate from '{0}'.", serverUri);
            var acme = contextFactory.Invoke(serverUri, key);
            var orderCtx = acme.Order(orderUri);
            var order = await orderCtx.Resource(cancellationToken);
            if (order.Status != OrderStatus.Valid)
            {
                throw new CertesCliException(string.Format(Strings.ErrorExportInvalidOrder, order.Status));
            }

            return (order.Certificate, await orderCtx.Download(preferredChain, cancellationToken));
        }

        private static void WriteJson(CommandContext context, object value)
        {
            context.Console.Output.WriteLine(JsonSerializer.Serialize(value, jsonSerializerSettings));
        }

        private static async Task WriteCreatedResource<T>(CommandContext commandContext, IResourceContext<T> resourceContext, CancellationToken cancellationToken)
        {
            T resource;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                resource = await resourceContext.Resource(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Creation succeeded; retain the only recovery handle even when
                // cancellation prevents the follow-up resource lookup.
                WriteJson(commandContext, new { location = resourceContext.Location });
                throw;
            }
            WriteJson(commandContext, new { location = resourceContext.Location, resource });
        }

        private async Task<IKey> ReadKey(string keyPath, string environmentVariableName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.IsNullOrWhiteSpace(keyPath))
            {
                return KeyFactory.FromPem(await fileUtil.ReadAllText(keyPath, cancellationToken));
            }

            var keyData = environmentVariables.GetVar(environmentVariableName);
            if (!string.IsNullOrWhiteSpace(keyData))
            {
                return KeyFactory.FromDer(Convert.FromBase64String(keyData));
            }

            return null;
        }

        private static void WriteUsageError(CommandContext context, string message)
        {
            var console = context.GetAnsiConsole(WritingTo.Error);
            console.Write(new Text(message, ErrorOptions.ErrorStyle));
            console.WriteLine();
        }

        private sealed class CliServiceProvider : IServiceProvider
        {
            private readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

            public void Add<T>(T service)
                where T : class
            {
                services[typeof(T)] = service;
            }

            public object GetService(Type serviceType)
                => services.TryGetValue(serviceType, out var service) ? service : null;
        }
    }

    internal sealed partial class ServerSetSettings
    {
        [Argument(0, "NEW_SERVER")]
        public Uri NewServer { get; init; }
    }

    internal sealed partial class ServerShowSettings
    {
        [Option("-s", "--server")]
        public Uri Server { get; init; }
    }

    internal sealed partial class AccountNewSettings
    {
        [Argument(0, "email")]
        public string Email { get; init; }

        [Option("--out-path", "--out")]
        public string OutPath { get; init; }

        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class AccountSetSettings
    {
        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Argument(0, "key-path")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class AccountShowSettings
    {
        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class AccountUpdateSettings
    {
        [Argument(0, "email")]
        public string Email { get; init; }

        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class OrderNewSettings
    {
        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }

        [VariadicArgument(0, "domains", MinimumCount = 1)]
        public string[] Domains { get; init; }

        [Option("--profile")]
        [HelpDescription("Certificate profile advertised by the server, for example 'shortlived'.")]
        public string Profile { get; init; }

        [Option("--replaces")]
        [HelpDescription("ARI certificate ID of the certificate this order replaces; see 'cert renewal-info'.")]
        public string Replaces { get; init; }
    }

    internal sealed partial class OrderListSettings
    {
        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class OrderShowSettings
    {
        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }

        [Argument(0, "order-id")]
        public Uri OrderId { get; init; }
    }

    internal sealed partial class OrderAuthzSettings
    {
        [Argument(0, "order-id")]
        public Uri OrderId { get; init; }

        [Argument(1, "domain")]
        public string Domain { get; init; }

        [Argument(2, "challenge-type")]
        public string ChallengeType { get; init; }

        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class OrderValidateSettings
    {
        [Argument(0, "order-id")]
        public Uri OrderId { get; init; }

        [Argument(1, "domain")]
        public string Domain { get; init; }

        [Argument(2, "challenge-type")]
        public string ChallengeType { get; init; }

        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class OrderFinalizeSettings
    {
        [Argument(0, "order-id")]
        public Uri OrderId { get; init; }

        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }

        [Option("--dn")]
        public string Dn { get; init; }

        [Option("--out-path", "--out")]
        public string OutPath { get; init; }

        [Option("--private-key")]
        public string PrivateKey { get; init; }

        [Option("--key-algorithm")]
        public KeyAlgorithm KeyAlgorithm { get; init; } = KeyAlgorithm.ES256;
    }

    internal sealed partial class CertificatePemSettings
    {
        [Argument(0, "order-id")]
        public Uri OrderId { get; init; }

        [Option("--preferred-chain")]
        public string PreferredChain { get; init; }

        [Option("--out-path", "--out")]
        public string OutPath { get; init; }

        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }
    }

    internal sealed partial class CertificateRenewalInfoSettings
    {
        [Argument(0, "cert-path")]
        [HelpDescription("Path to the certificate PEM; the first certificate is used.")]
        public string CertPath { get; init; }

        [Option("-s", "--server")]
        public Uri Server { get; init; }
    }

    internal sealed partial class CertificatePfxSettings
    {
        [Option("-s", "--server")]
        public Uri Server { get; init; }

        [Option("--key-path", "--key", "-k")]
        public string KeyPath { get; init; }

        [Option("--out-path", "--out")]
        public string OutPath { get; init; }

        [Option("--private-key")]
        public string PrivateKey { get; init; }

        [Option("--friendly-name")]
        public string FriendlyName { get; init; }

        [Option("--issuer")]
        public string Issuer { get; init; }

        [Option("--preferred-chain")]
        public string PreferredChain { get; init; }

        [Option("--legacy-encryption")]
        [HelpDescription("Use 3DES/RC2 instead of AES-256, for consumers such as Windows Server 2016 and earlier that cannot read AES-encrypted PFX files.")]
        public bool LegacyEncryption { get; init; }

        [Argument(0, "order-id")]
        public Uri OrderId { get; init; }

        [Argument(1, "password")]
        public string Password { get; init; }
    }
}
