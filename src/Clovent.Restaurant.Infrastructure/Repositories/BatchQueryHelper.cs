namespace Clovent.Restaurant.Infrastructure.Repositories;

/// <summary>Shared helper for chunked <c>IN (...)</c> queries that stay well below SQL Server's 2,100-parameter limit.</summary>
internal static class BatchQueryHelper
{
    internal const int DefaultChunkSize = 1000;

    internal static async Task<IReadOnlyCollection<TResult>> QueryInChunksAsync<TKey, TResult>(
        IEnumerable<TKey> keys,
        Func<IReadOnlyList<TKey>, CancellationToken, Task<List<TResult>>> fetchChunk,
        CancellationToken cancellationToken)
        where TKey : notnull
    {
        var distinct = keys.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return [];
        }

        if (distinct.Count <= DefaultChunkSize)
        {
            return await fetchChunk(distinct, cancellationToken).ConfigureAwait(false);
        }

        var results = new List<TResult>(distinct.Count);
        foreach (var chunk in distinct.Chunk(DefaultChunkSize))
        {
            var rows = await fetchChunk(chunk, cancellationToken).ConfigureAwait(false);
            results.AddRange(rows);
        }
        return results;
    }

    internal static string EscapeLikePattern(string term)
    {
        var escaped = term
            .Replace("[", "[[]", StringComparison.Ordinal)
            .Replace("%", "[%]", StringComparison.Ordinal)
            .Replace("_", "[_]", StringComparison.Ordinal);
        return $"%{escaped}%";
    }
}
