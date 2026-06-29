using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TccPrototype.Application.Abstractions;
using TccPrototype.Application.Services;
using TccPrototype.Infrastructure.Hashing;
using TccPrototype.Infrastructure.Messaging;
using TccPrototype.Infrastructure.Persistence;
using TccPrototype.Infrastructure.Repositories;

namespace TccPrototype.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBlockchainInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Blockchain")
            ?? "Data Source=blockchain.db";

        services.AddDbContext<BlockchainDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IFileRepository, FileRepository>();
        services.AddSingleton<IContentHashService, ContentHashService>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

        services.AddMassTransit(bus =>
        {
            bus.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(
                    configuration["RabbitMq:Host"] ?? "localhost",
                    configuration["RabbitMq:VirtualHost"] ?? "/",
                    host =>
                    {
                        host.Username(configuration["RabbitMq:Username"] ?? "guest");
                        host.Password(configuration["RabbitMq:Password"] ?? "guest");
                    });
            });
        });

        return services;
    }

    public static IServiceCollection AddCentralBlockchainInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Blockchain")
            ?? "Data Source=/data/blockchain-v2.db";

        services.AddDbContext<BlockchainDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IBlockRepository, BlockRepository>();
        services.AddScoped<BlockchainDatabaseInitializer>();
        services.AddSingleton(new SemaphoreSlim(1, 1));

        services.AddMassTransit(bus =>
        {
            bus.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(
                    configuration["RabbitMq:Host"] ?? "localhost",
                    configuration["RabbitMq:VirtualHost"] ?? "/",
                    host =>
                    {
                        host.Username(configuration["RabbitMq:Username"] ?? "guest");
                        host.Password(configuration["RabbitMq:Password"] ?? "guest");
                    });
            });
        });

        return services;
    }
}
