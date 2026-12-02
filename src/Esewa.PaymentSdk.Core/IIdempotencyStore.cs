using System.Collections.Concurrent;

namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Abstraction for tracking processed transactions to guarantee idempotency and prevent double-fulfillment.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Checks whether the given merchant transaction UUID has already been successfully processed.
    /// </summary>
    Task<bool> HasBeenProcessedAsync(string transactionUuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a transaction UUID and its corresponding eSewa gateway reference code as processed.
    /// </summary>
    Task MarkAsProcessedAsync(string transactionUuid, string transactionCode, CancellationToken cancellationToken = default);
}

/// <summary>
/// Thread-safe in-memory store for idempotency validation (suitable for single-instance or testing).
/// Distributed deployments should supply a Redis or database implementation.
/// </summary>
public class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, string> _processedTransactions = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public Task<bool> HasBeenProcessedAsync(string transactionUuid, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(transactionUuid))
        {
            return Task.FromResult(false);
        }

        bool exists = _processedTransactions.ContainsKey(transactionUuid);
        return Task.FromResult(exists);
    }

    /// <inheritdoc />
    public Task MarkAsProcessedAsync(string transactionUuid, string transactionCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(transactionUuid))
        {
            throw new ArgumentException("Transaction UUID cannot be empty.", nameof(transactionUuid));
        }

        _processedTransactions[transactionUuid] = transactionCode ?? string.Empty;
        return Task.CompletedTask;
    }
}
