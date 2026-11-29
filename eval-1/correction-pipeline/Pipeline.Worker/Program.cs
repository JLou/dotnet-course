using Pipeline;
using Pipeline.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHttpClient<PipelineProvider>();
builder.Services.AddTransient<IPipelineScheduler, PipelineScheduler>();
builder.Services.AddHostedService<Worker>();

using var host = builder.Build();
await host.RunAsync();
return Environment.ExitCode;
