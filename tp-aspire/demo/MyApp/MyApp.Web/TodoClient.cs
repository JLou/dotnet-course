using System.Net;
using System.Net.Http.Json;
using MyApp.Contracts;

namespace MyApp.Web;

public sealed record CreateTodoResult(
    TodoResponse? Todo,
    Dictionary<string, string[]>? Errors);

public sealed class TodoClient(HttpClient http)
{
    public async Task<List<TodoResponse>> GetTodosAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("/api/todos", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<TodoResponse>>(ct)
            ?? throw new InvalidOperationException("Réponse de liste vide.");
    }

    public async Task<CreateTodoResult> CreateAsync(
        CreateTodoRequest model, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("/api/todos", model, ct);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problem = await response.Content.ReadFromJsonAsync<ValidationError>(ct);
            if (problem?.Errors is not { Count: > 0 } errors)
                throw new HttpRequestException("Erreur 400 sans erreurs de validation.");

            return new CreateTodoResult(null, errors);
        }

        response.EnsureSuccessStatusCode();
        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>(ct)
            ?? throw new InvalidOperationException("Réponse de création vide.");
        return new CreateTodoResult(todo, null);
    }

    public async Task<TodoResponse?> GetTodoAsync(int id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"/api/todos/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TodoResponse>(ct);
    }

    private sealed class ValidationError
    {
        public Dictionary<string, string[]>? Errors { get; set; }
    }
}
