using System.Threading.Channels;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.ImportScriptRun;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.BackgroundServices;

namespace ImportService.Infrastructure.Scripts;

/// <summary>
/// Bridges an executing <see cref="IScriptStep"/> to the SSE channel and the in-memory
/// aggregate. Writes <see cref="ImportScriptProgressEvent"/> to the channel and calls
/// aggregate mutators, flushing to the database on a configurable interval.
/// </summary>
public sealed class RunProgressReporter : IRunProgressReporter
{
    private readonly ImportScriptRun _run;
    private readonly ChannelWriter<ImportScriptProgressEvent> _writer;
    private readonly TimeProvider _timeProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly int _flushIntervalItems;
    private readonly TimeSpan _flushInterval;

    private int _itemsSinceFlush;
    private DateTimeOffset _lastFlushedAt;

    public RunProgressReporter(
        ImportScriptRun run,
        ChannelWriter<ImportScriptProgressEvent> writer,
        TimeProvider timeProvider,
        IUnitOfWork unitOfWork,
        ImportScriptRunnerOptions options)
    {
        _run = run;
        _writer = writer;
        _timeProvider = timeProvider;
        _unitOfWork = unitOfWork;
        _flushIntervalItems = options.FlushIntervalItems;
        _flushInterval = options.FlushInterval;
        _lastFlushedAt = timeProvider.GetUtcNow();
    }

    public async ValueTask SetTotalAsync(int total, CancellationToken ct)
    {
        _run.SetTotalItems(total);

        var now = _timeProvider.GetUtcNow();
        await _writer.WriteAsync(new ProgressEvent(
            _run.Id,
            now,
            _run.ProcessedItems,
            _run.TotalItems,
            _run.SucceededItems,
            _run.FailedItems,
            CurrentStepName()), ct);

        // SetTotalItems is a structural update — flush immediately.
        await _unitOfWork.CommitAsync(ct);
        _lastFlushedAt = now;
        _itemsSinceFlush = 0;
    }

    public async ValueTask RecordItemAsync(bool succeeded, string? errorMessage, CancellationToken ct)
    {
        _run.RecordItemOutcome(succeeded);
        _itemsSinceFlush++;

        var now = _timeProvider.GetUtcNow();
        await _writer.WriteAsync(new ProgressEvent(
            _run.Id,
            now,
            _run.ProcessedItems,
            _run.TotalItems,
            _run.SucceededItems,
            _run.FailedItems,
            CurrentStepName()), ct);

        if (_itemsSinceFlush >= _flushIntervalItems || now - _lastFlushedAt >= _flushInterval)
        {
            await _unitOfWork.CommitAsync(ct);
            _itemsSinceFlush = 0;
            _lastFlushedAt = now;
        }
    }

    public async ValueTask PostMessageAsync(string message, CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow();
        await _writer.WriteAsync(new MessageEvent(_run.Id, now, message), ct);
    }

    private string? CurrentStepName()
    {
        var idx = _run.CurrentStepIndex;
        if (idx < 0 || idx >= _run.StepResults.Count)
            return null;
        return _run.StepResults[idx].StepName;
    }
}
