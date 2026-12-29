
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
 
using Npgsql;

namespace Cohesio.BuildingBlocks.Infrastructure.Idempotency;

/// <summary>
/// Persists and coordinates idempotency records using an Entity Framework database context.
/// </summary>
/// <typeparam name="TContext">The database context that stores idempotency records.</typeparam>
/// <param name="dbContext">The context used to query and persist idempotency records.</param>
/// <param name="clock">Provides UTC timestamps for idempotency record transitions.</param>
public sealed class IdempotencyStore<TContext>(
    TContext dbContext,
    IClock clock) : IIdempotencyStore
    where TContext : DbContext
{
    /// <summary>Attempts to create or retrieve the idempotency record for a request.</summary>
    /// <param name="request">The key, operation, scope, and request hash identifying the operation.</param>
    /// <param name="cancellationToken">A token that can cancel database operations.</param>
    /// <returns>An outcome describing whether the request acquired the record or matched an existing one.</returns>
    public async Task<IdempotencyAcquisitionResult> TryAcquireAsync(
        IdempotencyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var existingRecord = await FindRecordAsync(
            request,
            cancellationToken);

        if (existingRecord is not null)
        {
    
            if (existingRecord.Status == IdempotencyStatus.Completed &&
                existingRecord.ExpiresAtUtc <= clock.UtcNow)
            {
                dbContext.Remove(existingRecord);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            else
            {
                return GetExistingResult(existingRecord, request);
            }
        }

        var record = new IdempotencyRecord(
            request.Key,
            request.Scope,
            request.ScopeId,
            request.OperationName,
            request.RequestHash,
            IdempotencyHashAlgorithm.SHA256,
            clock);

        dbContext.Add(record);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            return IdempotencyAcquisitionResult.Acquired(record);
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
             
            Detach(record);

            var concurrentRecord = await FindRecordAsync(
                request,
                cancellationToken);

            if (concurrentRecord is null)
                throw;

            return GetExistingResult(concurrentRecord, request);
        }
    }

    /// <summary>Marks an acquired record as completed and stores its response and expiration time.</summary>
    /// <param name="recordId">The identifier of the record to complete.</param>
    /// <param name="response">The serialized response to retain for subsequent matching requests.</param>
    /// <param name="expiresAtUtc">The UTC time after which a completed record can be acquired again.</param>
    /// <param name="cancellationToken">A token that can cancel database operations.</param>
    /// <returns>A task that represents the asynchronous update.</returns>
    /// <exception cref="KeyNotFoundException">No record exists with the specified <paramref name="recordId"/>.</exception>
    public async Task CompleteAsync(
        Guid recordId,
        string response,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext
            .Set<IdempotencyRecord>()
            .SingleOrDefaultAsync(
                x => x.Id == recordId,
                cancellationToken);

        if (record is null)
        {
            throw new KeyNotFoundException(
                $"Idempotency record '{recordId}' was not found.");
        }

        record.Complete(response, expiresAtUtc, clock);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Marks an acquired record as failed with the specified failure code.</summary>
    /// <param name="recordId">The identifier of the record to fail.</param>
    /// <param name="failureCode">The code describing why processing failed.</param>
    /// <param name="cancellationToken">A token that can cancel database operations.</param>
    /// <returns>A task that represents the asynchronous update.</returns>
    /// <exception cref="KeyNotFoundException">No record exists with the specified <paramref name="recordId"/>.</exception>
    public async Task FailAsync(
        Guid recordId,
        string failureCode,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext
            .Set<IdempotencyRecord>()
            .SingleOrDefaultAsync(
                x => x.Id == recordId,
                cancellationToken);

        if (record is null)
        {
            throw new KeyNotFoundException(
                $"Idempotency record '{recordId}' was not found.");
        }

        record.Fail(failureCode, clock);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private Task<IdempotencyRecord?> FindRecordAsync(
        IdempotencyRequest request,
        CancellationToken cancellationToken)
    {
        return dbContext
            .Set<IdempotencyRecord>()
            .SingleOrDefaultAsync(
                x =>
                    x.Scope == request.Scope &&
                    x.ScopeId == request.ScopeId &&
                    x.OperationName == request.OperationName &&
                    x.Key == request.Key,
                cancellationToken);
    }

    private static IdempotencyAcquisitionResult GetExistingResult(
        IdempotencyRecord record,
        IdempotencyRequest request)
    {
        if (!string.Equals(
                record.RequestHash,
                request.RequestHash,
                StringComparison.Ordinal))
        {
            return IdempotencyAcquisitionResult.Conflict(record);
        }

        return record.Status switch
        {
            IdempotencyStatus.Processing =>
                IdempotencyAcquisitionResult.AlreadyProcessing(record),

            IdempotencyStatus.Completed =>
                IdempotencyAcquisitionResult.AlreadyCompleted(record),

            IdempotencyStatus.Failed =>
                IdempotencyAcquisitionResult.Failed(record),

            _ => throw new ArgumentOutOfRangeException(
                nameof(record.Status),
                record.Status,
                "Unknown idempotency status.")
        };
    }

    private void Detach(IdempotencyRecord record)
    {
        EntityEntry<IdempotencyRecord> entry =
            dbContext.Entry(record);

        entry.State = EntityState.Detached;
    }
}
