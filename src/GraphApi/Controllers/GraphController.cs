using GraphApi.Data.Services;
using GraphApi.Models.Dto;
using Microsoft.AspNetCore.Mvc;

namespace GraphApi.Controllers;

/// <summary>
/// API controller for graph traversal operations on the knowledge graph.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class GraphController(IArangoGraphService graphService, ILogger<GraphController> logger) : ControllerBase
{
    /// <summary>
    /// Find all paths between two nodes in the graph.
    /// </summary>
    /// <param name="startNodeId">Full document ID of the start node (e.g., "Concepts/123")</param>
    /// <param name="targetNodeId">Full document ID of the target node</param>
    /// <param name="maxDepth">Maximum path length (default: 3, max: 10)</param>
    /// <returns>List of paths found between the nodes</returns>
    [HttpGet("paths")]
    [ProducesResponseType(typeof(List<PathResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> FindPaths(
        [FromQuery] string startNodeId,
        [FromQuery] string targetNodeId,
        [FromQuery] int maxDepth = 3)
    {
        if (string.IsNullOrWhiteSpace(startNodeId) || string.IsNullOrWhiteSpace(targetNodeId))
        {
            return BadRequest("Both startNodeId and targetNodeId are required.");
        }

        if (maxDepth < 1 || maxDepth > 10)
        {
            return BadRequest("maxDepth must be between 1 and 10.");
        }

        logger.LogInformation(
            "Finding paths from {Start} to {Target} with maxDepth={MaxDepth}",
            startNodeId, targetNodeId, maxDepth);

        var paths = await graphService.FindPathsAsync(startNodeId, targetNodeId, maxDepth);

        logger.LogInformation("Found {Count} path(s)", paths.Count);

        return Ok(paths);
    }

    /// <summary>
    /// Expand the network from a starting node to discover all connected nodes.
    /// </summary>
    /// <param name="startNodeId">Full document ID of the starting node</param>
    /// <param name="maxDepth">Maximum traversal depth (default: 3, max: 5)</param>
    /// <returns>Network expansion result with all discovered nodes and paths</returns>
    [HttpGet("expand")]
    [ProducesResponseType(typeof(NetworkExpansionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExpandNetwork(
        [FromQuery] string startNodeId,
        [FromQuery] int maxDepth = 3)
    {
        if (string.IsNullOrWhiteSpace(startNodeId))
        {
            return BadRequest("startNodeId is required.");
        }

        if (maxDepth < 1 || maxDepth > 5)
        {
            return BadRequest("maxDepth must be between 1 and 5.");
        }

        // Verify the starting node exists
        var startNode = await graphService.GetNodeByIdAsync(startNodeId);
        if (startNode == null)
        {
            return NotFound($"Node not found: {startNodeId}");
        }

        logger.LogInformation(
            "Expanding network from {NodeId} with maxDepth={MaxDepth}",
            startNodeId, maxDepth);

        var result = await graphService.ExpandNetworkAsync(startNodeId, maxDepth);

        logger.LogInformation(
            "Network expansion found {Count} nodes in {Time}ms",
            result.Statistics.TotalNodes, result.Statistics.ExecutionTimeMs);

        return Ok(result);
    }

    /// <summary>
    /// Search for nodes by name across all collections.
    /// </summary>
    /// <param name="query">Search term (partial match, case-insensitive)</param>
    /// <param name="collection">Optional: filter by collection name (Concepts, Topics, Resources, Authors)</param>
    /// <param name="limit">Maximum results to return (default: 10, max: 100)</param>
    /// <returns>List of matching nodes</returns>
    [HttpGet("search")]
    [ProducesResponseType(typeof(List<NodeSearchResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchNodes(
        [FromQuery] string query,
        [FromQuery] string? collection = null,
        [FromQuery] int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest("Query parameter is required.");
        }

        if (limit < 1 || limit > 100)
        {
            return BadRequest("Limit must be between 1 and 100.");
        }

        logger.LogInformation(
            "Searching for '{Query}' in {Collection} (limit={Limit})",
            query, collection ?? "all collections", limit);

        var results = await graphService.SearchNodesAsync(query, collection, limit);

        logger.LogInformation("Search found {Count} result(s)", results.Count);

        return Ok(results);
    }

    /// <summary>
    /// Get a node by its full document ID.
    /// </summary>
    /// <param name="nodeId">Full document ID (e.g., "Concepts/123")</param>
    /// <returns>The node details</returns>
    [HttpGet("node")]
    [ProducesResponseType(typeof(PathNode), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNode([FromQuery] string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return BadRequest("nodeId is required.");
        }

        logger.LogInformation("Getting node {NodeId}", nodeId);

        var node = await graphService.GetNodeByIdAsync(nodeId);

        if (node == null)
        {
            return NotFound($"Node not found: {nodeId}");
        }

        return Ok(node);
    }
}
