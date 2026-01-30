using GraphApi.Models.Dto;

namespace GraphApi.Data.Services;

/// <summary>
/// Interface for ArangoDB graph operations.
/// </summary>
public interface IArangoGraphService
{
    /// <summary>
    /// Ensures all required collections and the graph exist in the database.
    /// </summary>
    Task EnsureCollectionsExistAsync();

    /// <summary>
    /// Finds all paths between two nodes using BFS traversal.
    /// </summary>
    /// <param name="startNodeId">Full document ID of the start node (e.g., "Concepts/123")</param>
    /// <param name="targetNodeId">Full document ID of the target node</param>
    /// <param name="maxDepth">Maximum path length (default: 3)</param>
    /// <returns>List of paths found</returns>
    Task<List<PathResult>> FindPathsAsync(string startNodeId, string targetNodeId, int maxDepth = 3);

    /// <summary>
    /// Expands the network from a starting node, discovering all connected nodes within N hops.
    /// </summary>
    /// <param name="startNodeId">Full document ID of the starting node</param>
    /// <param name="maxDepth">Maximum traversal depth</param>
    /// <returns>Network expansion result with all discovered nodes and paths</returns>
    Task<NetworkExpansionResult> ExpandNetworkAsync(string startNodeId, int maxDepth = 3);

    /// <summary>
    /// Searches for nodes by name across all collections.
    /// </summary>
    /// <param name="searchTerm">The search term</param>
    /// <param name="collection">Optional: filter by collection name</param>
    /// <param name="limit">Maximum results to return</param>
    /// <returns>List of matching nodes</returns>
    Task<List<NodeSearchResult>> SearchNodesAsync(string searchTerm, string? collection = null, int limit = 10);

    /// <summary>
    /// Gets a node by its full document ID.
    /// </summary>
    Task<PathNode?> GetNodeByIdAsync(string nodeId);
}
