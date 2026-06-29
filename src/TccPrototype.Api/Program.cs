using MassTransit;
using TccPrototype.Api.Endpoints;
using TccPrototype.Api.Consumers;
using TccPrototype.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var workerInstanceId = Guid.NewGuid().ToString("N");

builder.Services.AddMassTransit(bus =>
{
    bus.AddConsumer<FileCreatedConsumer>();
    bus.AddConsumer<FileUpdatedConsumer>();
    bus.AddConsumer<BlockSealedConsumer>();

    bus.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(
            builder.Configuration["RabbitMq:Host"] ?? "localhost",
            builder.Configuration["RabbitMq:VirtualHost"] ?? "/",
            host =>
            {
                host.Username(builder.Configuration["RabbitMq:Username"] ?? "guest");
                host.Password(builder.Configuration["RabbitMq:Password"] ?? "guest");
            });

        cfg.ReceiveEndpoint($"worker-{workerInstanceId}-file-created-events", endpoint =>
        {
            endpoint.ConfigureConsumer<FileCreatedConsumer>(context);
        });

        cfg.ReceiveEndpoint($"worker-{workerInstanceId}-file-updated-events", endpoint =>
        {
            endpoint.ConfigureConsumer<FileUpdatedConsumer>(context);
        });

        cfg.ReceiveEndpoint($"worker-{workerInstanceId}-block-sealed-events", endpoint =>
        {
            endpoint.ConfigureConsumer<BlockSealedConsumer>(context);
        });
    });
});

builder.Services.AddSingleton<WorkerBlockStore>();
builder.Services.AddHttpClient<CentralNodeClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["CentralNode:BaseUrl"] ?? "http://localhost:8081");
});

var app = builder.Build();

await SyncWorkerBlockStoreAsync(app);

app.MapFilesEndpoints();
app.MapBlocksEndpoints();

app.Run();

static async Task SyncWorkerBlockStoreAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var centralNodeClient = scope.ServiceProvider.GetRequiredService<CentralNodeClient>();
    var workerBlockStore = scope.ServiceProvider.GetRequiredService<WorkerBlockStore>();

    var openBlock = await centralNodeClient.GetCurrentBlockAsync();
    if (openBlock is null)
    {
        throw new InvalidOperationException("Unable to load the current open block from the central node.");
    }

    workerBlockStore.Seed(openBlock);
}
