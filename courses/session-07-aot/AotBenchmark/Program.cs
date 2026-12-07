using System.Text.Json.Serialization;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default));

var app = builder.Build();

TodoResponse[] todos =
[
    new(1, "Prepare the demo", false),
    new(2, "Run the benchmark", true),
    new(3, "Discuss the results", false)
];

app.MapGet("/todos", (CancellationToken _) => TypedResults.Ok(todos))
    .WithName("GetTodos")
    .WithSummary("Return the fixed benchmark dataset");

app.Run();

/// <summary>A task returned by the benchmark API.</summary>
public sealed record TodoResponse(int Id, string Title, bool IsComplete);

[JsonSerializable(typeof(TodoResponse[]))]
internal partial class AppJsonSerializerContext : JsonSerializerContext;
