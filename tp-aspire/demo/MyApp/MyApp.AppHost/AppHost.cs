var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddSqlServer("sql")
    .WithDataVolume()
    .AddDatabase("todos");

var keycloak = builder.AddKeycloak("keycloak", 8090)
    .WithDataVolume()
    .WithRealmImport(Path.Combine(builder.AppHostDirectory, "Keycloak"));

var api = builder.AddProject<Projects.MyApp_ApiService>("apiservice")
    .WithReference(database)
    .WaitFor(database)
    .WaitFor(keycloak);

builder.AddProject<Projects.MyApp_Web>("webfrontend", launchProfileName: "https")
    .WithReference(api)
    .WaitFor(api)
    .WaitFor(keycloak);

builder.Build().Run();
