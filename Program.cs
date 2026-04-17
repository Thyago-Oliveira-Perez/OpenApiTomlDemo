using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// ── Scalar UI (points to our /openapi.json endpoint) ──────────────────────────
app.MapScalarApiReference(options =>
{
    options.WithOpenApiRoutePattern("/openapi.json")
           .WithTitle("Notes API");
});


// ── In-memory "database" ───────────────────────────────────────────────────────

var notes = new List<Note>
{
    new(1, "Buy groceries",  false),
    new(2, "Walk the dog",   true),
    new(3, "Read a book",    false),
};
var nextId = 4;

// ── API endpoints ──────────────────────────────────────────────────────────────

app.MapGet("/notes", () => notes)
   .WithSummary("List all notes");

app.MapGet("/notes/{id}", (int id) =>
    notes.FirstOrDefault(n => n.Id == id) is { } note
        ? Results.Ok(note)
        : Results.NotFound())
   .WithSummary("Get a note by ID");

app.MapPost("/notes", (NoteRequest req) =>
{
    var note = new Note(nextId++, req.Text, false);
    notes.Add(note);
    return Results.Created($"/notes/{note.Id}", note);
})
.WithSummary("Create a new note");

app.MapPut("/notes/{id}", (int id, NoteRequest req) =>
{
    var idx = notes.FindIndex(n => n.Id == id);
    if (idx == -1) return Results.NotFound();
    notes[idx] = notes[idx] with { Text = req.Text };
    return Results.Ok(notes[idx]);
})
.WithSummary("Update a note's text");

app.MapDelete("/notes/{id}", (int id) =>
{
    var removed = notes.RemoveAll(n => n.Id == id);
    return removed > 0 ? Results.NoContent() : Results.NotFound();
})
.WithSummary("Delete a note");

app.MapPatch("/notes/{id}/done", (int id) =>
{
    var idx = notes.FindIndex(n => n.Id == id);
    if (idx == -1) return Results.NotFound();
    notes[idx] = notes[idx] with { Done = true };
    return Results.Ok(notes[idx]);
})
.WithSummary("Mark a note as done");

// ── OpenAPI schema endpoints ───────────────────────────────────────────────────

var schema = BuildSchema();

app.MapGet("/openapi.json", async (HttpContext ctx) =>
{
    var json = await schema.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0);
    ctx.Response.ContentType = "application/json";
    await ctx.Response.WriteAsync(json);
})
.WithSummary("Download the OpenAPI schema as JSON")
.ExcludeFromDescription();

app.MapGet("/openapi.toml", async (HttpContext ctx) =>
{
    var toml = await schema.SerializeAsTomlAsync(OpenApiSpecVersion.OpenApi3_0);
    ctx.Response.ContentType = "application/toml";
    await ctx.Response.WriteAsync(toml);
})
.WithSummary("Download the OpenAPI schema as TOML")
.ExcludeFromDescription();

app.Run();

// ── Schema builder ─────────────────────────────────────────────────────────────

static OpenApiDocument BuildSchema() => new()
{
    Info = new OpenApiInfo
    {
        Title       = "Notes API",
        Version     = "1.0",
        Description = "A minimal CRUD API to demo Microsoft.OpenApi TOML export.",
    },
    Servers = [new OpenApiServer { Url = "http://localhost:5000" }],
    Paths   = new OpenApiPaths
    {
        ["/notes"] = new OpenApiPathItem
        {
            Operations = new Dictionary<HttpMethod, OpenApiOperation>
            {
                [HttpMethod.Get] = new OpenApiOperation
                {
                    OperationId = "ListNotes",
                    Summary     = "List all notes",

                    Responses   = new OpenApiResponses
                    {
                        ["200"] = new OpenApiResponse { Description = "OK" },
                    },
                },
                [HttpMethod.Post] = new OpenApiOperation
                {
                    OperationId = "CreateNote",
                    Summary     = "Create a new note",

                    Responses   = new OpenApiResponses
                    {
                        ["201"] = new OpenApiResponse { Description = "Created" },
                    },
                },
            },
        },
        ["/notes/{id}"] = new OpenApiPathItem
        {
            Operations = new Dictionary<HttpMethod, OpenApiOperation>
            {
                [HttpMethod.Get] = new OpenApiOperation
                {
                    OperationId = "GetNote",
                    Summary     = "Get a note by ID",

                    Parameters  =
                    [
                        new OpenApiParameter
                        {
                            Name     = "id",
                            In       = ParameterLocation.Path,
                            Required = true,
                            Schema   = new OpenApiSchema { Type = JsonSchemaType.Integer },
                        },
                    ],
                    Responses = new OpenApiResponses
                    {
                        ["200"] = new OpenApiResponse { Description = "OK" },
                        ["404"] = new OpenApiResponse { Description = "Not found" },
                    },
                },
                [HttpMethod.Put] = new OpenApiOperation
                {
                    OperationId = "UpdateNote",
                    Summary     = "Update a note's text",

                    Responses   = new OpenApiResponses
                    {
                        ["200"] = new OpenApiResponse { Description = "OK" },
                        ["404"] = new OpenApiResponse { Description = "Not found" },
                    },
                },
                [HttpMethod.Delete] = new OpenApiOperation
                {
                    OperationId = "DeleteNote",
                    Summary     = "Delete a note",

                    Responses   = new OpenApiResponses
                    {
                        ["204"] = new OpenApiResponse { Description = "No content" },
                        ["404"] = new OpenApiResponse { Description = "Not found" },
                    },
                },
            },
        },
        ["/notes/{id}/done"] = new OpenApiPathItem
        {
            Operations = new Dictionary<HttpMethod, OpenApiOperation>
            {
                [HttpMethod.Patch] = new OpenApiOperation
                {
                    OperationId = "MarkDone",
                    Summary     = "Mark a note as done",

                    Responses   = new OpenApiResponses
                    {
                        ["200"] = new OpenApiResponse { Description = "OK" },
                        ["404"] = new OpenApiResponse { Description = "Not found" },
                    },
                },
            },
        },
    },
};

// ── Models ─────────────────────────────────────────────────────────────────────

record Note(int Id, string Text, bool Done);
record NoteRequest(string Text);
