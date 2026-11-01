using FluentValidation;
using MyApp.Contracts;
using MyApp.Web;
using MyApp.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddRazorComponents();
builder.Services.AddScoped<IValidator<CreateTodoRequest>, CreateTodoValidator>();
builder.Services.AddHttpClient<TodoClient>(client =>
    client.BaseAddress = new Uri("https+http://apiservice"));

var app = builder.Build();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();
app.MapDefaultEndpoints();
app.Run();
