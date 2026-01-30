# ArangoDB Graph API with .NET 10

A sample project demonstrating graph traversal patterns using ArangoDB and .NET 10. This is the companion code for the article ["Mastering Graph Traversal in ArangoDB"](https://dotnet-talk.com) on dotnet-talk.com.

## Overview

This project implements a Knowledge Graph API that demonstrates:

- **BFS Path Finding** - Find all paths between two nodes with PRUNE optimization
- **Network Expansion** - Discover all connected nodes within N hops
- **Full-text Search** - Search nodes across multiple collections
- **Schema Validation** - Automatic JSON schema generation from C# models

## Project Structure

```
├── src/
│   ├── GraphApi/                 # ASP.NET Core Web API
│   ├── GraphApi.Data/            # Data access layer (ArangoDB service)
│   └── GraphApi.Models/          # Document and DTO models
├── docker-compose.yml            # ArangoDB container setup
└── GraphApi.sln
```

## Prerequisites

- .NET 10 SDK
- Docker (for running ArangoDB)

## Getting Started

### 1. Start ArangoDB

```bash
docker-compose up -d
```

### 2. Create the Database

1. Open http://localhost:8529
2. Login with `root` / `rootpassword`
3. Create a database named `knowledge_graph`

### 3. Run the API

```bash
cd src/GraphApi
dotnet run
```

The API will be available at http://localhost:5000 with Swagger UI at the root.

## API Endpoints

| Endpoint | Description |
|----------|-------------|
| `GET /api/graph/paths` | Find paths between two nodes |
| `GET /api/graph/expand` | Expand network from a starting node |
| `GET /api/graph/search` | Search nodes by name |
| `GET /api/graph/node` | Get a specific node by ID |

## Knowledge Graph Model

The graph consists of four vertex collections:

- **Concepts** - Core ideas and technologies
- **Topics** - Category groupings
- **Resources** - Learning materials (articles, videos, tutorials)
- **Authors** - Content creators

Connected by the **Relationships** edge collection with types:
- `RelatesTo`, `BelongsToTopic`, `PrerequisiteOf`, `Explains`, `AuthoredBy`, `References`, `ExpertIn`, `SubtopicOf`

## Key AQL Patterns

### BFS Path Finding with PRUNE

```aql
FOR v, e, p IN 1..@maxDepth ANY @startVertex
    @@edgeCollection
    PRUNE v._id == @targetVertex
    OPTIONS { bfs: true, uniqueVertices: 'path' }
    FILTER v._id == @targetVertex
    LIMIT 50
    RETURN { vertices: p.vertices, edges: p.edges }
```

### Network Expansion with Global Uniqueness

```aql
FOR v, e, p IN 1..@maxDepth ANY @startVertex
    @@edgeCollection
    OPTIONS { uniqueVertices: 'global', bfs: true }
    LIMIT 2000
    RETURN {
        vertex: v,
        depth: LENGTH(p.vertices) - 1,
        pathVertexIds: p.vertices[*]._id
    }
```

## License

MIT License - See [LICENSE](LICENSE) for details.

## Related

- [dotnet-talk.com](https://dotnet-talk.com) - .NET development blog
- [ArangoDB Documentation](https://docs.arangodb.com/)
- [ArangoDBNetStandard](https://github.com/Actify-Inc/arangodb-net-standard)
