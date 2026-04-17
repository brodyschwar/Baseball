namespace ImportService.Domain.Enums;

public enum FailureMode
{
    /// <summary>
    /// Failed items are recorded and execution continues. The job completes with
    /// <c>Status = Completed</c> even if <c>FailedRows &gt; 0</c>. Default mode.
    /// </summary>
    ContinueOnError,

    /// <summary>
    /// Any item failure immediately halts processing. Remaining rows are left Pending.
    /// The job transitions to <c>Failed</c>.
    /// </summary>
    StopOnFirstFailure,
}
