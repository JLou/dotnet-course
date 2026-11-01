namespace MyApp.Contracts;

public sealed class CreateTodoRequest
{
    public string Title { get; set; } = "";
}

public sealed record TodoResponse(int Id, string Title, bool IsCompleted);
