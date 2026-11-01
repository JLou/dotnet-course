var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddSqlServer("sql")
    .WithDataVolume()
    .AddDatabase("todos");

var api = builder.AddProject<Projects.MyApp_ApiService>("apiservice")
    .WithReference(database)
    .WaitFor(database);

builder.AddProject<Projects.MyApp_Web>("webfrontend")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
