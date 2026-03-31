using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var connString = "Host=localhost;Port=5432;Database=test;Username=postgres;Password=1";

var app = builder.Build();
app.UseCors();

app.MapGet("/api/items", async () =>
{
    var items = new List<object>();
    await using var conn = new NpgsqlConnection(connString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("SELECT id, text, created_at FROM elastic_test ORDER BY id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        items.Add(new { id = reader.GetInt32(0), text = reader.GetString(1), created_at = reader.GetDateTime(2) });
    }
    return Results.Ok(items);
});

app.MapPost("/api/items", async (ItemRequest req) =>
{
    await using var conn = new NpgsqlConnection(connString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("INSERT INTO elastic_test (text) VALUES (@text) RETURNING id", conn);
    cmd.Parameters.AddWithValue("text", req.Text);
    var id = await cmd.ExecuteScalarAsync();
    return Results.Ok(new { id });
});

app.MapDelete("/api/items/{id:int}", async (int id) =>
{
    await using var conn = new NpgsqlConnection(connString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("DELETE FROM elastic_test WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("id", id);
    await cmd.ExecuteNonQueryAsync();
    return Results.Ok();
});

app.Run();

record ItemRequest(string Text);
