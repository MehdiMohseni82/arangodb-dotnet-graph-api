using ArangoDBNetStandard;
using ArangoDBNetStandard.CollectionApi.Models;
using ArangoDBNetStandard.GraphApi.Models;
using ArangoDBNetStandard.IndexApi.Models;
using ArangoDBNetStandard.Transport.Http;
using GraphApi.Data.Settings;
using GraphApi.Models.Documents;
using GraphApi.Models.Dto;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NJsonSchema;
using System.Diagnostics;

namespace GraphApi.Data.Services;

/// <summary>
/// ArangoDB graph service implementation for knowledge graph operations.
/// </summary>
public class ArangoGraphService : IArangoGraphService
{
    // Collection names
    public static readonly string CONCEPTS_COLLECTION = "Concepts";
    public static readonly string TOPICS_COLLECTION = "Topics";
    public static readonly string RESOURCES_COLLECTION = "Resources";
    public static readonly string AUTHORS_COLLECTION = "Authors";
    public static readonly string RELATIONSHIPS_COLLECTION = "Relationships";
    public static readonly string KNOWLEDGE_GRAPH = "KnowledgeGraph";

    private readonly HttpApiTransport _httpApiTransport;
    private readonly ArangoDBClient _client;
    private readonly ArangoSettings _settings;
    private readonly ILogger<ArangoGraphService> _logger;

    public ArangoGraphService(IOptions<ArangoSettings> settings, ILogger<ArangoGraphService> logger)
    {
        _settings = settings.Value;
        _logger = logger;

        // Configure HTTP client with authentication
        var httpClient = new HttpClient
        {
            BaseAddress = new Uri($"{_settings.Url}/_db/{_settings.Database}/"),
            Timeout = TimeSpan.FromMinutes(5)
        };

        var credentials = Convert.ToBase64String(
            System.Text.Encoding.ASCII.GetBytes($"{_settings.UserName}:{_settings.Password}"));
        httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);

        _httpApiTransport = new HttpApiTransport(httpClient, HttpContentType.Json);
        _client = new ArangoDBClient(_httpApiTransport);

        _logger.LogDebug("ArangoGraphService initialized successfully");
    }

    #region Collection Setup

    public async Task EnsureCollectionsExistAsync()
    {
        await CreateDocumentCollectionWithSchemaAsync<ConceptDocument>(CONCEPTS_COLLECTION);
        await CreateDocumentCollectionWithSchemaAsync<TopicDocument>(TOPICS_COLLECTION);
        await CreateDocumentCollectionWithSchemaAsync<ResourceDocument>(RESOURCES_COLLECTION);
        await CreateDocumentCollectionWithSchemaAsync<AuthorDocument>(AUTHORS_COLLECTION);
        await CreateEdgeCollectionAsync(RELATIONSHIPS_COLLECTION);
        await CreateGraphAsync();

        _logger.LogInformation("All collections and graph verified/created");
    }

    private async Task CreateDocumentCollectionWithSchemaAsync<T>(string collectionName)
    {
        try
        {
            var existingCollections = await _client.Collection.GetCollectionsAsync();
            if (existingCollections.Result.Any(c => c.Name == collectionName))
            {
                _logger.LogDebug("Collection {Collection} already exists", collectionName);
                return;
            }

            // Generate JSON schema from the document type
            var schema = JsonSchema.FromType<T>();
            var schemaJson = schema.ToJson();

            await _client.Collection.PostCollectionAsync(new PostCollectionBody
            {
                Name = collectionName,
                Type = CollectionType.Document,
                Schema = new CollectionSchema
                {
                    Rule = System.Text.Json.JsonDocument.Parse(schemaJson).RootElement,
                    Level = CollectionSchemaLevel.Moderate,
                    Message = $"Document does not match {collectionName} schema"
                }
            });

            // Create full-text index for searchable fields
            await CreateFullTextIndexAsync(collectionName);

            _logger.LogInformation("Created collection {Collection} with schema validation", collectionName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating collection {Collection}", collectionName);
            throw;
        }
    }

    private async Task CreateEdgeCollectionAsync(string collectionName)
    {
        try
        {
            var existingCollections = await _client.Collection.GetCollectionsAsync();
            if (existingCollections.Result.Any(c => c.Name == collectionName))
            {
                _logger.LogDebug("Edge collection {Collection} already exists", collectionName);
                return;
            }

            await _client.Collection.PostCollectionAsync(new PostCollectionBody
            {
                Name = collectionName,
                Type = CollectionType.Edge
            });

            // Create indexes for efficient edge lookups
            await _client.Index.PostIndexAsync(collectionName, new PostIndexBody
            {
                Type = IndexType.Persistent,
                Fields = new List<string> { "_from", "_to" }
            });

            await _client.Index.PostIndexAsync(collectionName, new PostIndexBody
            {
                Type = IndexType.Persistent,
                Fields = new List<string> { "type" }
            });

            _logger.LogInformation("Created edge collection {Collection}", collectionName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating edge collection {Collection}", collectionName);
            throw;
        }
    }

    private async Task CreateFullTextIndexAsync(string collectionName)
    {
        try
        {
            // Create persistent index on name/title field for fast searches
            var indexField = collectionName switch
            {
                RESOURCES_COLLECTION => "title",
                _ => "name"
            };

            await _client.Index.PostIndexAsync(collectionName, new PostIndexBody
            {
                Type = IndexType.Persistent,
                Fields = new List<string> { indexField }
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not create index on {Collection}", collectionName);
        }
    }

    private async Task CreateGraphAsync()
    {
        try
        {
            var existingGraphs = await _client.Graph.GetGraphsAsync();
            if (existingGraphs.Graphs.Any(g => g._key == KNOWLEDGE_GRAPH))
            {
                _logger.LogDebug("Graph {Graph} already exists", KNOWLEDGE_GRAPH);
                return;
            }

            await _client.Graph.PostGraphAsync(new PostGraphBody
            {
                Name = KNOWLEDGE_GRAPH,
                EdgeDefinitions = new List<EdgeDefinition>
                {
                    new EdgeDefinition
                    {
                        Collection = RELATIONSHIPS_COLLECTION,
                        From = new List<string> { CONCEPTS_COLLECTION, TOPICS_COLLECTION, RESOURCES_COLLECTION, AUTHORS_COLLECTION },
                        To = new List<string> { CONCEPTS_COLLECTION, TOPICS_COLLECTION, RESOURCES_COLLECTION, AUTHORS_COLLECTION }
                    }
                }
            });

            _logger.LogInformation("Created graph {Graph}", KNOWLEDGE_GRAPH);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating graph {Graph}", KNOWLEDGE_GRAPH);
            throw;
        }
    }

    #endregion

    #region Path Finding

    public async Task<List<PathResult>> FindPathsAsync(string startNodeId, string targetNodeId, int maxDepth = 3)
    {
        var stopwatch = Stopwatch.StartNew();
        var results = new List<PathResult>();

        try
        {
            _logger.LogInformation("Finding paths from {Start} to {Target} (maxDepth={Depth})",
                startNodeId, targetNodeId, maxDepth);

            // BFS traversal with PRUNE optimization for efficient path finding
            // PRUNE stops exploring branches once the target is found
            const string query = @"
                FOR v, e, p IN 1..@maxDepth ANY @startVertex
                    @@edgeCollection
                    PRUNE v._id == @targetVertex
                    OPTIONS { bfs: true, uniqueVertices: 'path' }
                    FILTER v._id == @targetVertex
                    LIMIT 50
                    RETURN {
                        vertices: p.vertices,
                        edges: p.edges
                    }";

            var bindVars = new Dictionary<string, object>
            {
                { "startVertex", startNodeId },
                { "targetVertex", targetNodeId },
                { "@edgeCollection", RELATIONSHIPS_COLLECTION },
                { "maxDepth", maxDepth }
            };

            var response = await _client.Cursor.PostCursorAsync<dynamic>(query, bindVars);
            var seenPaths = new HashSet<string>();

            foreach (var path in response.Result)
            {
                var pathResult = ProcessPathResult(path);
                if (pathResult != null)
                {
                    // Deduplicate paths based on vertex sequence
                    var pathSignature = string.Join("->", pathResult.Path.Select(p => p.Id));
                    if (seenPaths.Add(pathSignature))
                    {
                        results.Add(pathResult);
                    }
                }
            }

            stopwatch.Stop();
            _logger.LogInformation("Found {Count} paths in {Time}ms", results.Count, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding paths from {Start} to {Target}", startNodeId, targetNodeId);
        }

        return results;
    }

    private PathResult? ProcessPathResult(dynamic path)
    {
        var vertices = path.vertices as IEnumerable<dynamic>;
        var edges = path.edges as IEnumerable<dynamic>;

        if (vertices == null) return null;

        var result = new PathResult();
        var position = 1;
        double totalWeight = 0;

        foreach (var vertex in vertices)
        {
            string vertexId = vertex._id?.ToString() ?? "";
            string vertexKey = vertex._key?.ToString() ?? "";
            string collection = vertexId.Split('/').FirstOrDefault() ?? "";

            result.Path.Add(new PathNode
            {
                Position = position++,
                Id = vertexKey,
                Collection = collection,
                Label = GetNodeLabel(vertex, collection)
            });
        }

        if (edges != null)
        {
            foreach (var edge in edges)
            {
                string fromId = edge._from?.ToString() ?? "";
                string toId = edge._to?.ToString() ?? "";
                double weight = edge.weight != null ? (double)edge.weight : 1.0;
                totalWeight += weight;

                var pathEdge = new PathEdge
                {
                    From = fromId.Split('/').LastOrDefault() ?? "",
                    To = toId.Split('/').LastOrDefault() ?? "",
                    EdgeId = edge._id?.ToString(),
                    Type = edge.type != null ? (int?)Convert.ToInt32(edge.type) : null,
                    TypeName = edge.type != null ? ((EdgeType)(int)edge.type).ToString() : null,
                    Weight = weight
                };

                // Extract metadata if present
                if (edge.metadata != null)
                {
                    try
                    {
                        pathEdge.Metadata = new Dictionary<string, string>();
                        foreach (var prop in edge.metadata)
                        {
                            pathEdge.Metadata[prop.Name.ToString()] = prop.Value?.ToString() ?? "";
                        }
                    }
                    catch { }
                }

                result.Edges.Add(pathEdge);
            }
        }

        result.TotalWeight = totalWeight;
        return result;
    }

    #endregion

    #region Network Expansion

    public async Task<NetworkExpansionResult> ExpandNetworkAsync(string startNodeId, int maxDepth = 3)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new NetworkExpansionResult
        {
            StartNodeId = startNodeId,
            MaxDepth = maxDepth
        };

        try
        {
            _logger.LogInformation("Expanding network from {Start} (maxDepth={Depth})", startNodeId, maxDepth);

            // BFS traversal that tracks paths to each discovered node
            // uniqueVertices: 'global' ensures each vertex is visited only once (shortest path)
            const string query = @"
                LET startDoc = DOCUMENT(@startVertex)
                LET traversalResults = (
                    FOR v, e, p IN 1..@maxDepth ANY @startVertex
                        @@edgeCollection
                        OPTIONS {
                            uniqueVertices: 'global',
                            bfs: true
                        }
                        LIMIT 2000
                        RETURN {
                            vertex: v,
                            edge: e,
                            depth: LENGTH(p.vertices) - 1,
                            pathVertexIds: p.vertices[*]._id,
                            pathEdges: (
                                FOR edge IN p.edges
                                    RETURN {
                                        _id: edge._id,
                                        _from: edge._from,
                                        _to: edge._to,
                                        type: edge.type,
                                        metadata: edge.metadata
                                    }
                            )
                        }
                )
                RETURN {
                    startVertex: startDoc,
                    results: traversalResults
                }";

            var bindVars = new Dictionary<string, object>
            {
                { "startVertex", startNodeId },
                { "maxDepth", maxDepth },
                { "@edgeCollection", RELATIONSHIPS_COLLECTION }
            };

            var response = await _client.Cursor.PostCursorAsync<dynamic>(query, bindVars);

            foreach (var data in response.Result)
            {
                // Add the starting vertex
                if (data.startVertex != null)
                {
                    AddTraversalNode(result.Nodes, data.startVertex, 0);
                }

                // Process traversal results
                var traversalResults = data.results as IEnumerable<dynamic>;
                if (traversalResults != null)
                {
                    foreach (var item in traversalResults)
                    {
                        ProcessTraversalItem(result.Nodes, item);
                    }
                }
            }

            // Calculate statistics
            stopwatch.Stop();
            result.Statistics = new TraversalStatistics
            {
                TotalNodes = result.Nodes.Count,
                ExecutionTimeMs = stopwatch.ElapsedMilliseconds,
                NodesByDepth = result.Nodes.Values
                    .GroupBy(n => n.Depth)
                    .ToDictionary(g => g.Key, g => g.Count())
            };

            _logger.LogInformation("Network expansion found {Count} nodes in {Time}ms",
                result.Nodes.Count, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error expanding network from {Start}", startNodeId);
        }

        return result;
    }

    private void AddTraversalNode(Dictionary<string, TraversalNode> nodes, dynamic vertex, int depth)
    {
        string vertexId = vertex._id?.ToString() ?? "";
        if (string.IsNullOrEmpty(vertexId) || nodes.ContainsKey(vertexId)) return;

        string vertexKey = vertex._key?.ToString() ?? "";
        string collection = vertexId.Split('/').FirstOrDefault() ?? "";

        nodes[vertexId] = new TraversalNode
        {
            NodeId = vertexId,
            NodeKey = vertexKey,
            Collection = collection,
            Label = GetNodeLabel(vertex, collection),
            Depth = depth,
            PathVertexIds = new List<string> { vertexId },
            PathEdges = new List<TraversalEdge>()
        };
    }

    private void ProcessTraversalItem(Dictionary<string, TraversalNode> nodes, dynamic item)
    {
        var vertex = item.vertex;
        if (vertex == null) return;

        string vertexId = vertex._id?.ToString() ?? "";
        if (string.IsNullOrEmpty(vertexId) || nodes.ContainsKey(vertexId)) return;

        string vertexKey = vertex._key?.ToString() ?? "";
        string collection = vertexId.Split('/').FirstOrDefault() ?? "";
        int depth = item.depth != null ? (int)item.depth : 0;

        var node = new TraversalNode
        {
            NodeId = vertexId,
            NodeKey = vertexKey,
            Collection = collection,
            Label = GetNodeLabel(vertex, collection),
            Depth = depth,
            PathVertexIds = new List<string>(),
            PathEdges = new List<TraversalEdge>()
        };

        // Extract path vertex IDs
        var pathVertexIds = item.pathVertexIds as IEnumerable<dynamic>;
        if (pathVertexIds != null)
        {
            foreach (var vid in pathVertexIds)
            {
                node.PathVertexIds.Add(vid?.ToString() ?? "");
            }
        }

        // Extract path edges
        var pathEdges = item.pathEdges as IEnumerable<dynamic>;
        if (pathEdges != null)
        {
            foreach (var edge in pathEdges)
            {
                var traversalEdge = new TraversalEdge
                {
                    EdgeId = edge._id?.ToString() ?? "",
                    From = edge._from?.ToString() ?? "",
                    To = edge._to?.ToString() ?? "",
                    Type = edge.type != null ? (int?)Convert.ToInt32(edge.type) : null
                };

                if (edge.metadata != null)
                {
                    try
                    {
                        traversalEdge.Metadata = new Dictionary<string, string>();
                        foreach (var prop in edge.metadata)
                        {
                            traversalEdge.Metadata[prop.Name.ToString()] = prop.Value?.ToString() ?? "";
                        }
                    }
                    catch { }
                }

                node.PathEdges.Add(traversalEdge);
            }
        }

        nodes[vertexId] = node;
    }

    #endregion

    #region Search

    public async Task<List<NodeSearchResult>> SearchNodesAsync(string searchTerm, string? collection = null, int limit = 10)
    {
        var results = new List<NodeSearchResult>();

        try
        {
            _logger.LogInformation("Searching for '{Term}' in {Collection}", searchTerm, collection ?? "all collections");

            var collections = collection != null
                ? new[] { collection }
                : new[] { CONCEPTS_COLLECTION, TOPICS_COLLECTION, RESOURCES_COLLECTION, AUTHORS_COLLECTION };

            foreach (var coll in collections)
            {
                var searchField = coll == RESOURCES_COLLECTION ? "title" : "name";

                // Case-insensitive partial match search
                var query = $@"
                    FOR doc IN @@collection
                        FILTER CONTAINS(LOWER(doc.{searchField}), LOWER(@term))
                        LIMIT @limit
                        RETURN {{
                            _id: doc._id,
                            _key: doc._key,
                            label: doc.{searchField},
                            collection: @collectionName
                        }}";

                var bindVars = new Dictionary<string, object>
                {
                    { "@collection", coll },
                    { "term", searchTerm },
                    { "limit", limit },
                    { "collectionName", coll }
                };

                var response = await _client.Cursor.PostCursorAsync<dynamic>(query, bindVars);

                foreach (var item in response.Result)
                {
                    results.Add(new NodeSearchResult
                    {
                        Id = item._id?.ToString() ?? "",
                        Key = item._key?.ToString() ?? "",
                        Collection = item.collection?.ToString() ?? "",
                        Label = item.label?.ToString() ?? "",
                        MatchedField = searchField,
                        Score = 1.0 // Simple scoring for now
                    });
                }
            }

            _logger.LogInformation("Search found {Count} results", results.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for '{Term}'", searchTerm);
        }

        return results.Take(limit).ToList();
    }

    public async Task<PathNode?> GetNodeByIdAsync(string nodeId)
    {
        try
        {
            var query = @"
                LET doc = DOCUMENT(@nodeId)
                RETURN doc";

            var bindVars = new Dictionary<string, object> { { "nodeId", nodeId } };
            var response = await _client.Cursor.PostCursorAsync<dynamic>(query, bindVars);

            var doc = response.Result.FirstOrDefault();
            if (doc == null) return null;

            string docId = doc._id?.ToString() ?? "";
            string collection = docId.Split('/').FirstOrDefault() ?? "";

            return new PathNode
            {
                Position = 0,
                Id = doc._key?.ToString() ?? "",
                Collection = collection,
                Label = GetNodeLabel(doc, collection)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting node {NodeId}", nodeId);
            return null;
        }
    }

    #endregion

    #region Helpers

    private static string GetNodeLabel(dynamic vertex, string collection)
    {
        return collection switch
        {
            "Resources" => vertex.title?.ToString() ?? vertex._key?.ToString() ?? "Unknown",
            _ => vertex.name?.ToString() ?? vertex._key?.ToString() ?? "Unknown"
        };
    }

    #endregion
}
