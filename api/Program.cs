using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});
builder.Services.AddHttpClient();

var connString = "Host=localhost;Port=5432;Database=test;Username=postgres;Password=1";
var electricUrl = "http://localhost:3000/v1/shape";

// Electric protocol query params that should be passed through from client
var electricParams = new HashSet<string>
{
    "offset", "handle", "live", "cursor", "shape_id", "columns", "where"
};

var app = builder.Build();
app.UseCors();

// Electric proxy — controls table access, forwards shape requests to Electric
app.MapGet("/api/shape/{table}", async (string table, HttpRequest request, HttpResponse response, IHttpClientFactory httpFactory) =>
{
    // Only allow known tables
    if (table != "elastic_test")
    {
        response.StatusCode = 403;
        return;
    }

    var originUrl = new UriBuilder(electricUrl);
    var query = System.Web.HttpUtility.ParseQueryString(string.Empty);

    // Set the table server-side (client never controls this directly)
    query["table"] = table;

    // Pass through Electric protocol params from the client
    foreach (var key in request.Query.Keys)
    {
        if (electricParams.Contains(key))
            query[key] = request.Query[key];
    }

    originUrl.Query = query.ToString();

    var httpClient = httpFactory.CreateClient();
    var electricResponse = await httpClient.GetAsync(originUrl.ToString(), HttpCompletionOption.ResponseHeadersRead);

    // Forward status code
    response.StatusCode = (int)electricResponse.StatusCode;

    // Forward all headers except encoding/length ones
    var skipHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "content-encoding", "content-length", "transfer-encoding" };

    foreach (var h in electricResponse.Headers.Concat(electricResponse.Content.Headers))
    {
        if (skipHeaders.Contains(h.Key)) continue;
        response.Headers[h.Key] = h.Value.ToArray();
    }

    // Stream the body
    await electricResponse.Content.CopyToAsync(response.Body);
});

// Write endpoints — Electric is read-only, so writes go through here to Postgres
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
