var builder = DistributedApplication.CreateBuilder(args);

var folder = Environment.SpecialFolder.LocalApplicationData;
var path = Environment.GetFolderPath(folder);

var sqlite = builder.AddSqlite("wex-cards-db", path, "wex-cards.db");

var migrator = builder.AddProject<Projects.Wex_Cards_Migrator>("migrator")
    .WithEnvironment("ConnectionStrings__CardDb", sqlite.Resource.ConnectionStringExpression.Format)
    .WithReference(sqlite)
    .WaitFor(sqlite);

var server = builder.AddProject<Projects.Wex_Cards_Server>("server")
    .WithEnvironment("ConnectionStrings__CardDb", sqlite.Resource.ConnectionStringExpression.Format)
    .WaitFor(migrator)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

builder.Build().Run();
