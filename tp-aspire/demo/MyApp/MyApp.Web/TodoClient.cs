using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using MyApp.Contracts;

namespace MyApp.Web;

public sealed record CreateTodoResult(
    TodoResponse? Todo,
    Dictionary<string, string[]>? Errors);

public sealed class TodoClient(HttpClient http, IHttpContextAccessor contexts)
{
    private async Task<HttpRequestMessage> AuthorizedRequestAsync(HttpMethod method, string uri)
    {
        var context = contexts.HttpContext
            ?? throw new InvalidOperationException("Requête HTTP SSR absente.");
        var token = await context.GetTokenAsync(
            CookieAuthenticationDefaults.AuthenticationScheme, "access_token");
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Jeton absent sur une requête protégée.");

        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        using var request = await AuthorizedRequestAsync(HttpMethod.Delete, $"/api/todos/{id}");
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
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
        using var request = await AuthorizedRequestAsync(HttpMethod.Post, "/api/todos");
        request.Content = JsonContent.Create(model);
        using var response = await http.SendAsync(request, ct);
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
