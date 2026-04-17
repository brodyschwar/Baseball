using System.Collections.Concurrent;
using System.Threading.Channels;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.ValueObjects;

namespace ImportService.Infrastructure.Scripts;

/// <summary>
/// Singleton registry of active SSE channels, one per in-flight <see cref="ImportScriptRun"/>.
/// The background runner writes events; the SSE endpoint reads via <c>await foreach</c>.
/// </summary>
public sealed class ImportScriptRunChannelRegistry
{
    private const int ChannelCapacity = 1000;

    private readonly ConcurrentDictionary<ImportScriptRunId, Channel<ImportScriptProgressEvent>> _channels = new();

    /// <summary>
    /// Creates and registers a new bounded channel for the given run.
    /// Must be called by the runner before any events are written.
    /// </summary>
    public Channel<ImportScriptProgressEvent> Register(ImportScriptRunId runId)
    {
        var channel = Channel.CreateBounded<ImportScriptProgressEvent>(
            new BoundedChannelOptions(ChannelCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true,
            });

        _channels[runId] = channel;
        return channel;
    }

    /// <summary>
    /// Returns the channel for an active run, or <c>null</c> if the run is not currently streaming.
    /// </summary>
    public Channel<ImportScriptProgressEvent>? TryGet(ImportScriptRunId runId) =>
        _channels.TryGetValue(runId, out var channel) ? channel : null;

    /// <summary>
    /// Removes the channel for a run after the runner has completed the channel
    /// and the SSE endpoint has drained it.
    /// </summary>
    public void Unregister(ImportScriptRunId runId) =>
        _channels.TryRemove(runId, out _);
}
