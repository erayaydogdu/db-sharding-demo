# Database Sharding Demo with .NET 10, Angular, and PostgreSQL

A full-stack educational application demonstrating **horizontal database sharding** with hash-based distribution across multiple PostgreSQL instances.

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                      Angular Frontend                         │
│   (Admin UI + Dashboard + Routing Calculator)               │
└─────────────────────────┬───────────────────────────────────┘
                          │ HTTP/REST
┌─────────────────────────▼───────────────────────────────────┐
│                    .NET 10 Web API                           │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │Shard Router │  │  User API   │  │  Shard Monitor API  │  │
│  └─────────────┘  └─────────────┘  └─────────────────────┘  │
└─────────────────────────┬───────────────────────────────────┘
                          │
┌─────────────────────────▼───────────────────────────────────┐
│              Docker Compose (4 PostgreSQL)                   │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐   │
│  │ Meta DB  │  │ Shard 1  │  │ Shard 2  │  │ Shard 3  │   │
│  │  (5432)  │  │  (5433)  │  │  (5434)  │  │  (5435)  │   │
│  └──────────┘  └──────────┘  └──────────┘  └──────────┘   │
└─────────────────────────────────────────────────────────────┘
```

## Features

- **Hash-Based Sharding**: Users distributed using `|hash(userId)| % 3 + 1`
- **Cross-Shard Queries**: Parallel queries to all shards with result aggregation
- **Real-time Dashboard**: Monitor shard health, user distribution, and latency
- **1M Test Records**: Bogus data seeder for performance testing
- **Educational Components**: Inline code comments and UI explanations
- **Swagger API**: Interactive API documentation

## Quick Start

### 1. Start Databases

```bash
docker-compose up -d
```

This starts:
- PostgreSQL Meta (port 5432) - stores user-to-shard mappings
- PostgreSQL Shard 1 (port 5433) - user data shard
- PostgreSQL Shard 2 (port 5434) - user data shard
- PostgreSQL Shard 3 (port 5435) - user data shard
- pgAdmin (port 5050) - database administration

### 2. Initialize Databases

```bash
# Initialize metadata database
curl -X POST http://localhost:5000/api/shards/initialize

# Or from the WebAPI project
dotnet run --project src/WebAPI
dotnet run --project src/Seeder
```

### 3. Seed 1 Million Users

```bash
dotnet run --project src/Seeder
```

This generates 1M users across 3 shards with Bogus fake data.

### 4. Run the API

```bash
dotnet run --project src/WebAPI
```

API runs at: http://localhost:5000
Swagger UI: http://localhost:5000/swagger

### 5. Run the Frontend

```bash
cd src/frontend
npm install
npm start
```

Frontend runs at: http://localhost:4200

## API Endpoints

### Shard Management

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/shards` | List all shards with status |
| GET | `/api/shards/{id}` | Get specific shard info |
| GET | `/api/shards/distribution` | User count per shard |
| POST | `/api/shards/refresh` | Refresh shard health status |
| POST | `/api/shards/initialize` | Initialize shard metadata |

### User Operations

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/users` | Create new user (auto-sharded) |
| GET | `/api/users/{id}` | Get user by ID (auto-routed) |
| GET | `/api/users` | Get all users (cross-shard) |
| GET | `/api/users/search/country/{country}` | Search by country |
| GET | `/api/users/{id}/routing` | View routing explanation |
| PUT | `/api/users/{id}` | Update user |
| DELETE | `/api/users/{id}` | Delete user |

## Sharding Logic

### Hash-Based Routing

```csharp
/// <summary>
/// Routes user to shard using: |hash(userId)| % totalShards + 1
/// </summary>
public int GetShardId(Guid userId)
{
    var hash = Math.Abs(userId.GetHashCode());
    var shardIndex = hash % 3;  // 0, 1, or 2
    return shardIndex + 1;       // 1, 2, or 3
}
```

### Cross-Shard Query Pattern

```csharp
/// <summary>
/// Queries all shards in parallel and aggregates results.
/// </summary>
public async Task<CrossShardResult<T>> QueryAllShardsAsync<T>()
{
    var tasks = Enumerable.Range(1, 3)
        .Select(shardId => QueryShardAsync(shardId));

    var results = await Task.WhenAll(tasks);
    return AggregateResults(results);
}
```

## Key Files

```
src/
├── WebAPI/
│   ├── Controllers/
│   │   ├── UsersController.cs     # User CRUD with sharding
│   │   └── ShardsController.cs    # Shard management
│   ├── Services/
│   │   ├── UserService.cs         # User business logic
│   │   └── ShardService.cs        # Shard monitoring
│   ├── Data/
│   │   ├── Contexts/
│   │   │   ├── MetadataDbContext.cs    # Meta database
│   │   │   └── ShardDbContext.cs       # Data shards
│   │   └── Factories/
│   │       └── ShardDbContextFactory.cs
│   └── Models/
│       ├── User.cs                # User entity
│       └── ShardModels.cs         # DTOs
├── Seeder/
│   └── Program.cs                 # 1M user seeder
└── frontend/
    └── src/app/
        ├── components/
        │   ├── dashboard.component.ts
        │   ├── users.component.ts
        │   ├── shards.component.ts
        │   └── routing.component.ts
        └── services/
            └── api.service.ts
```

## Technologies

- **Backend**: .NET 10, EF Core 10, Npgsql 10
- **Frontend**: Angular 18+, TypeScript 5.x
- **Database**: PostgreSQL 17
- **Containerization**: Docker, Docker Compose
- **API Docs**: Swagger/OpenAPI 3.0
- **Test Data**: Bogus

## Learning Points

1. **Hash Sharding**: Distributes data evenly without central lookup
2. **Cross-Shard Queries**: Fan-out pattern with parallel execution
3. **Metadata Management**: Tracking user-to-shard mappings
4. **Shard Health**: Monitoring and failover considerations
5. **Performance**: Query latency across distributed databases

## pgAdmin Access

- URL: http://localhost:5050
- Email: admin@example.com
- Password: admin

Add servers pointing to:
- Meta: localhost:5432 (postgres/postgres)
- Shard 1: localhost:5433
- Shard 2: localhost:5434
- Shard 3: localhost:5435

## License

MIT
