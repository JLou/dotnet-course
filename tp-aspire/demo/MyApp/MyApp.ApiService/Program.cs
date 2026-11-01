using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MyApp.Contracts;
using MyApp.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("todos")
        ?? throw new InvalidOperationException("Connexion 'todos' absente.")));
builder.Services.AddScoped<IValidator<CreateTodoRequest>, CreateTodoValidator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<TodoDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Une requête mal formée reste une erreur client (400), pas une panne (500).
    StatusCodeSelector = exception =>
        exception is BadHttpRequestException badRequest ? badRequest.StatusCode : 500
});

app.Use(async (context, next) =>
{
    app.Logger.LogInformation("Début {Method} {Path}",
        context.Request.Method, context.Request.Path);
    await next(context);
    app.Logger.LogInformation("Fin {Status}", context.Response.StatusCode);
});

app.MapGet("/api/todos", async (TodoDbContext db, CancellationToken ct) =>
    await db.Todos.AsNoTracking()
        .OrderBy(todo => todo.Id)
        .Select(todo => new TodoResponse(todo.Id, todo.Title, todo.IsCompleted))
        .ToListAsync(ct));

app.MapGet("/api/todos/{id:int}", async (int id, TodoDbContext db, CancellationToken ct) =>
{
    var todo = await db.Todos.AsNoTracking()
        .Where(todo => todo.Id == id)
        .Select(todo => new TodoResponse(todo.Id, todo.Title, todo.IsCompleted))
        .SingleOrDefaultAsync(ct);

    return todo is null ? Results.NotFound() : Results.Ok(todo);
});

app.MapPost("/api/todos", async (
    CreateTodoRequest request,
    IValidator<CreateTodoRequest> validator,
    TodoDbContext db,
    CancellationToken ct) =>
{
    var validation = await validator.ValidateAsync(request, ct);
    if (!validation.IsValid)
        return Results.ValidationProblem(validation.ToDictionary());

    var todo = new TodoItem { Title = request.Title.Trim() };
    db.Todos.Add(todo);
    await db.SaveChangesAsync(ct);

    return Results.Created($"/api/todos/{todo.Id}",
        new TodoResponse(todo.Id, todo.Title, todo.IsCompleted));
});

app.MapDefaultEndpoints();
app.Run();
