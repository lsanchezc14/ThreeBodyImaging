var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject("threebodyimaging", "..\\ThreeBodyImaging.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health");

builder.Build().Run();
