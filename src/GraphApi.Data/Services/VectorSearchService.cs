using ArangoDBNetStandard;
using ArangoDBNetStandard.CursorApi.Models;
using GraphApi.Models.Dtos;

namespace GraphApi.Data.Services;

/// <summary>
/// Performs vector similarity search across ArangoDB collections
/// using the experimental vector index with post-filtering.
/// </summary>
public class VectorSearchService
{
    private readonly IArangoDBClient _client;
    private readonly string _database;

    // Over-fetch ratio: retrieve 3x the requested limit before filtering.
    // This compensates for ArangoDB's lack of pre-filter support on vector indexes.
    private const int OverFetchMultiplier = 3;

    public VectorSearchService(IArangoDBClient client, string database)
    {
        _client = client;
        _database = database;
    }

    /// <summary>
    /// Searches for semantically similar vertices using vector cosine similarity.
    ///
    /// ArangoDB's vector index doesn't support pre-filtering, so we use the
    /// over-fetch + post-filter pattern:
    /// 1. Retrieve OverFetchMultiplier × limit candidates from the vector index
    /// 2. Apply metadata filters (collection type, date range, properties)
    /// 3. Return the top 'limit' results after filtering
    /// </summary>
    public async Task<List<VectorSearchResult>> SearchAsync(
        float[] queryVector,
        VectorSearchRequest request)
    {
        var results = new List<VectorSearchResult>();
        var collections = request.Collections?.Length > 0
            ? request.Collections
            : new[] { "Concepts", "Topics", "Resources", "Authors" };

        foreach (var collection in collections)
        {
            var aql = """
                LET candidates = (
                    FOR doc IN @@collection
                        LET score = APPROX_NEAR_COSINE(doc.vector, @queryVector, @fetchLimit)
                        SORT score DESC
                        RETURN MERGE(doc, { _score: score })
                )
                FOR item IN candidates
                    FILTER item._score >= @minScore
                    FILTER @createdAfter == null OR item.createdAt >= @createdAfter
                    FILTER @createdBefore == null OR item.createdAt <= @createdBefore
                    SORT item._score DESC
                    LIMIT @limit
                    RETURN {
                        id: item._id,
                        key: item._key,
                        collection: @collectionName,
                        name: item.name != null ? item.name : item.title,
                        description: item.description,
                        score: item._score
                    }
                """;

            var bindVars = new Dictionary<string, object>
            {
                ["@collection"] = collection,
                ["collectionName"] = collection,
                ["queryVector"] = queryVector,
                ["fetchLimit"] = request.Limit * OverFetchMultiplier,
                ["minScore"] = request.MinScore ?? 0.5,
                ["createdAfter"] = request.CreatedAfter?.ToString("o"),
                ["createdBefore"] = request.CreatedBefore?.ToString("o"),
                ["limit"] = request.Limit
            };

            var cursor = await _client.Cursor.PostCursorAsync<VectorSearchResult>(
                new PostCursorBody
                {
                    Query = aql,
                    BindVars = bindVars
                },
                _database);

            results.AddRange(cursor.Result);
        }

        return results
            .OrderByDescending(r => r.Score)
            .Take(request.Limit)
            .ToList();
    }
}
