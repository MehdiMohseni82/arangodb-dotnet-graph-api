namespace GraphApi.Data.Settings;

/// <summary>
/// Configuration settings for ArangoDB connection.
/// </summary>
public class ArangoSettings
{
    /// <summary>
    /// The ArangoDB server URL (e.g., "http://localhost:8529")
    /// </summary>
    public required string Url { get; set; }

    /// <summary>
    /// Username for authentication
    /// </summary>
    public required string UserName { get; set; }

    /// <summary>
    /// Password for authentication
    /// </summary>
    public required string Password { get; set; }

    /// <summary>
    /// The database name to connect to
    /// </summary>
    public required string Database { get; set; }
}
