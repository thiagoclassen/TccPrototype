using TccPrototype.CentralHost.Endpoints;
using TccPrototype.Infrastructure;
using TccPrototype.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCentralBlockchainInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<BlockchainDatabaseInitializer>();
    await initializer.InitializeAsync();
}

app.MapChainEndpoints();

app.Run();
