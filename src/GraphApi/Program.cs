using GraphApi.Data.Services;
using GraphApi.Data.Settings;

var builder = WebApplication.CreateBuilder(args);

// Add controllers
builder.Services.AddControllers();

// Configure CORS for development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// Configure ArangoDB settings
builder.Services.Configure<ArangoSettings>(
    builder.Configuration.GetSection("ArangoSettings"));

// Register services
builder.Services.AddScoped<IArangoGraphService, ArangoGraphService>();

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Knowledge Graph API",
        Version = "v1",
        Description = "API for graph traversal operations on a knowledge graph using ArangoDB"
    });
});

var app = builder.Build();

// Initialize database collections on startup
using (var scope = app.Services.CreateScope())
{
    var graphService = scope.ServiceProvider.GetRequiredService<IArangoGraphService>();
    await graphService.EnsureCollectionsExistAsync();
}

// Configure the HTTP request pipeline
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Knowledge Graph API v1");
    options.RoutePrefix = string.Empty; // Serve Swagger UI at root
});

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();
