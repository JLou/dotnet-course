using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapHub<NotificationHub>("/hubs/notifications");
app.Run();

public sealed class NotificationHub : Hub
{
    public async Task SendNotification(string message)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 200)
            throw new HubException("Le message doit contenir entre 1 et 200 caractères.");

        await Clients.All.SendAsync("ReceiveNotification", message.Trim());
    }
}
