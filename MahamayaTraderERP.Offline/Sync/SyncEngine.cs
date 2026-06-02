using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Offline.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>
/// Default store-and-forward synchronization engine. Pushes queued local changes
/// to the server, pulls remote changes, and resolves conflicts via the configured
/// <see cref="IConflictResolver"/>.
/// </summary>
public sealed class SyncEngine : ISyncEngine
{
    private readonly LocalDbContext _db;
    private readonly ISyncApiClient _api;
    private readonly IConflictResolver _resolver;
    private readonly IConnectivityService _connectivity;
    private readonly IDeviceIdProvider _deviceIdProvider;
    private readonly SyncOptions _options;
    private readonly ILogger<SyncEngine> _logger;

    private SyncStatus _status = SyncStatus.Offline;

    /// <summary>Initializes a new instance of the <see cref="SyncEngine"/> class.</summary>
    public SyncEngine(
        LocalDbContext db,
        ISyncApiClient api,
        IConflictResolver resolver,
        IConnectivityService connectivity,
        IDeviceIdProvider deviceIdProvider,
        IOptions<SyncOptions> options,
        ILogger<SyncEngine> logger)
    {
        _db = db;
        _api = api;
        _resolver = resolver;
        _connectivity = connectivity;
        _deviceIdProvider = deviceIdProvider;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public SyncStatus Status => _status;

    /// <inheritdoc />
    public event Action<SyncStatus>? StatusChanged;

    /// <inheritdoc />
    public async Task<SyncResult> SynchronizeAsync(CancellationToken cancellationToken = default)
    {
        if (!_connectivity.IsOnline)
        {
            SetStatus(SyncStatus.Offline);
            return new SyncResult { Status = SyncStatus.Offline };
        }

        SetStatus(SyncStatus.Synchronizing);

        var errors = new List<string>();
        int pushed = 0, pulled = 0, conflicts = 0, failed = 0;

        try
        {
            SyncResult push = await PushInternalAsync(cancellationToken);
            pushed = push.Pushed;
            failed = push.Failed;
            errors.AddRange(push.Errors);

            SyncResult pull = await PullInternalAsync(cancellationToken);
            pulled = pull.Pulled;
            conflicts = pull.Conflicts;
            errors.AddRange(pull.Errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Synchronization failed.");
            errors.Add(ex.Message);
        }

        SyncStatus finalStatus = errors.Count == 0 ? SyncStatus.Online : SyncStatus.SyncFailed;
        SetStatus(finalStatus);

        return new SyncResult
        {
            Pushed = pushed,
            Pulled = pulled,
            Conflicts = conflicts,
            Failed = failed,
            Errors = errors,
            Status = finalStatus
        };
    }

    /// <inheritdoc />
    public async Task<SyncResult> PushAsync(CancellationToken cancellationToken = default)
    {
        SetStatus(SyncStatus.Synchronizing);
        SyncResult result = await PushInternalAsync(cancellationToken);
        SetStatus(result.Errors.Count == 0 ? SyncStatus.Online : SyncStatus.SyncFailed);
        return result;
    }

    /// <inheritdoc />
    public async Task<SyncResult> PullAsync(CancellationToken cancellationToken = default)
    {
        SetStatus(SyncStatus.Synchronizing);
        SyncResult result = await PullInternalAsync(cancellationToken);
        SetStatus(result.Errors.Count == 0 ? SyncStatus.Online : SyncStatus.SyncFailed);
        return result;
    }

    private async Task<SyncResult> PushInternalAsync(CancellationToken cancellationToken)
    {
        List<OutboxEntry> pending = await _db.Outbox
            .Where(o => o.State != OutboxEntryState.Sent && o.Attempts < _options.MaxAttempts)
            .OrderBy(o => o.CreatedAt)
            .Take(_options.PushBatchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return new SyncResult { Status = SyncStatus.Online };
        }

        var changes = pending
            .Select(o => new ChangeEnvelope(
                o.EntityType, o.EntityId, o.Operation, o.PayloadJson, o.Version, o.DeviceId, o.CreatedAt))
            .ToList();

        try
        {
            PushResponse response = await _api.PushAsync(
                new PushRequest(_deviceIdProvider.DeviceId, changes), cancellationToken);

            var accepted = response.AcceptedEntityIds.ToHashSet();
            // Server-rejected conflicts are resolved server-authoritatively: the
            // client will receive the winning version on the next pull, so the
            // outbox entry is marked done rather than retried indefinitely.
            var resolved = response.Conflicts.Select(c => c.EntityId).ToHashSet();
            foreach (OutboxEntry entry in pending)
            {
                if (accepted.Contains(entry.EntityId) || resolved.Contains(entry.EntityId))
                {
                    entry.State = OutboxEntryState.Sent;
                }
            }

            await _db.SaveChangesAsync(cancellationToken);

            return new SyncResult
            {
                Pushed = accepted.Count,
                Conflicts = response.Conflicts.Count,
                Status = SyncStatus.Online
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Push failed; {Count} entries will be retried.", pending.Count);
            foreach (OutboxEntry entry in pending)
            {
                entry.Attempts++;
                entry.State = OutboxEntryState.Failed;
                entry.LastError = ex.Message;
            }

            await _db.SaveChangesAsync(cancellationToken);
            return new SyncResult { Failed = pending.Count, Errors = new[] { ex.Message }, Status = SyncStatus.SyncFailed };
        }
    }

    private async Task<SyncResult> PullInternalAsync(CancellationToken cancellationToken)
    {
        SyncCheckpoint checkpoint =
            await _db.Checkpoints.FindAsync(new object[] { SyncCheckpoint.SingletonId }, cancellationToken)
            ?? new SyncCheckpoint();

        bool isNewCheckpoint = _db.Entry(checkpoint).State == EntityState.Detached;

        PullResponse response;
        try
        {
            response = await _api.PullAsync(
                new PullRequest(_deviceIdProvider.DeviceId, checkpoint.LastPulledAtUtc), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Pull failed.");
            return new SyncResult { Errors = new[] { ex.Message }, Status = SyncStatus.SyncFailed };
        }

        int pulled = 0, conflicts = 0;
        var errors = new List<string>();

        _db.SuppressOutbox = true;
        try
        {
            foreach (ChangeEnvelope change in response.Changes)
            {
                try
                {
                    if (await ApplyRemoteChangeAsync(change, cancellationToken))
                    {
                        pulled++;
                    }
                    else
                    {
                        conflicts++;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to apply change for {Type} {Id}.", change.EntityType, change.EntityId);
                    errors.Add($"{change.EntityType}/{change.EntityId}: {ex.Message}");
                }
            }

            checkpoint.LastPulledAtUtc = response.ServerTimeUtc;
            if (isNewCheckpoint)
            {
                _db.Checkpoints.Add(checkpoint);
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            _db.SuppressOutbox = false;
        }

        return new SyncResult { Pulled = pulled, Conflicts = conflicts, Errors = errors, Status = SyncStatus.Online };
    }

    /// <summary>Applies one remote change. Returns <c>true</c> if applied, <c>false</c> if local was kept.</summary>
    private async Task<bool> ApplyRemoteChangeAsync(ChangeEnvelope change, CancellationToken cancellationToken)
    {
        Type? clrType = SyncableTypes.Resolve(change.EntityType);
        if (clrType is null)
        {
            return false;
        }

        var incoming = (AuditableEntity)SyncJson.Deserialize(change.PayloadJson, clrType)!;

        var existing = await _db.FindAsync(clrType, new object[] { change.EntityId }, cancellationToken)
            as AuditableEntity;

        if (existing is null)
        {
            _db.Add(incoming);
            return true;
        }

        if (_resolver.Resolve(existing, change) == ConflictResolution.AcceptRemote)
        {
            _db.Entry(existing).CurrentValues.SetValues(incoming);
            return true;
        }

        return false;
    }

    private void SetStatus(SyncStatus status)
    {
        if (_status == status)
        {
            return;
        }

        _status = status;
        StatusChanged?.Invoke(status);
    }
}
