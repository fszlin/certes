namespace Certes.Cli
{
    /// <summary>
    /// Process exit codes returned by the Certes CLI.
    /// </summary>
    internal enum CertesCliExitCode
    {
        /// <summary>
        /// The command completed successfully.
        /// </summary>
        Success = 0,

        /// <summary>
        /// The command failed while performing an operation.
        /// </summary>
        OperationError = 1,

        /// <summary>
        /// The command line was invalid or could not be parsed.
        /// </summary>
        UsageError = 2,

        /// <summary>
        /// The invocation was cancelled by the user.
        /// </summary>
        Cancelled = 130,
    }
}
