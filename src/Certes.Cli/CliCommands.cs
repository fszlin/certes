using System.Threading;
using System.Threading.Tasks;
using AnyCli.Commands.Execution;

namespace Certes.Cli
{
    internal sealed class ServerSetCommand(CliCoreSpectre cli) : IAsyncCommand<ServerSetSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, ServerSetSettings settings, CancellationToken cancellationToken)
            => cli.ServerSetAsync(context, settings, cancellationToken);
    }

    internal sealed class ServerShowCommand(CliCoreSpectre cli) : IAsyncCommand<ServerShowSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, ServerShowSettings settings, CancellationToken cancellationToken)
            => cli.ServerShowAsync(context, settings, cancellationToken);
    }

    internal sealed class AccountNewCommand(CliCoreSpectre cli) : IAsyncCommand<AccountNewSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, AccountNewSettings settings, CancellationToken cancellationToken)
            => cli.AccountNewAsync(context, settings, cancellationToken);
    }

    internal sealed class AccountSetCommand(CliCoreSpectre cli) : IAsyncCommand<AccountSetSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, AccountSetSettings settings, CancellationToken cancellationToken)
            => cli.AccountSetAsync(context, settings, cancellationToken);
    }

    internal sealed class AccountShowCommand(CliCoreSpectre cli) : IAsyncCommand<AccountShowSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, AccountShowSettings settings, CancellationToken cancellationToken)
            => cli.AccountShowAsync(context, settings, cancellationToken);
    }

    internal sealed class AccountUpdateCommand(CliCoreSpectre cli) : IAsyncCommand<AccountUpdateSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, AccountUpdateSettings settings, CancellationToken cancellationToken)
            => cli.AccountUpdateAsync(context, settings, cancellationToken);
    }

    internal sealed class OrderNewCommand(CliCoreSpectre cli) : IAsyncCommand<OrderNewSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, OrderNewSettings settings, CancellationToken cancellationToken)
            => cli.OrderNewAsync(context, settings, cancellationToken);
    }

    internal sealed class OrderListCommand(CliCoreSpectre cli) : IAsyncCommand<OrderListSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, OrderListSettings settings, CancellationToken cancellationToken)
            => cli.OrderListAsync(context, settings, cancellationToken);
    }

    internal sealed class OrderShowCommand(CliCoreSpectre cli) : IAsyncCommand<OrderShowSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, OrderShowSettings settings, CancellationToken cancellationToken)
            => cli.OrderShowAsync(context, settings, cancellationToken);
    }

    internal sealed class OrderAuthzCommand(CliCoreSpectre cli) : IAsyncCommand<OrderAuthzSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, OrderAuthzSettings settings, CancellationToken cancellationToken)
            => cli.OrderAuthzAsync(context, settings, cancellationToken);
    }

    internal sealed class OrderValidateCommand(CliCoreSpectre cli) : IAsyncCommand<OrderValidateSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, OrderValidateSettings settings, CancellationToken cancellationToken)
            => cli.OrderValidateAsync(context, settings, cancellationToken);
    }

    internal sealed class OrderFinalizeCommand(CliCoreSpectre cli) : IAsyncCommand<OrderFinalizeSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, OrderFinalizeSettings settings, CancellationToken cancellationToken)
            => cli.OrderFinalizeAsync(context, settings, cancellationToken);
    }

    internal sealed class CertificatePemCommand(CliCoreSpectre cli) : IAsyncCommand<CertificatePemSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, CertificatePemSettings settings, CancellationToken cancellationToken)
            => cli.CertificatePemAsync(context, settings, cancellationToken);
    }

    internal sealed class CertificateRenewalInfoCommand(CliCoreSpectre cli) : IAsyncCommand<CertificateRenewalInfoSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, CertificateRenewalInfoSettings settings, CancellationToken cancellationToken)
            => cli.CertificateRenewalInfoAsync(context, settings, cancellationToken);
    }

    internal sealed class CertificatePfxCommand(CliCoreSpectre cli) : IAsyncCommand<CertificatePfxSettings, CertesCliExitCode>
    {
        public Task<CertesCliExitCode> ExecuteAsync(CommandContext context, CertificatePfxSettings settings, CancellationToken cancellationToken)
            => cli.CertificatePfxAsync(context, settings, cancellationToken);
    }
}
