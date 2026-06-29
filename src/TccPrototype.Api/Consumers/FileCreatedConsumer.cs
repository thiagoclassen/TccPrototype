using MassTransit;
using TccPrototype.Api.Services;
using TccPrototype.Domain.Events;

namespace TccPrototype.Api.Consumers;

public sealed class FileCreatedConsumer : IConsumer<FileCreatedEvent>
{
    private readonly WorkerBlockStore _workerBlockStore;

    public FileCreatedConsumer(WorkerBlockStore workerBlockStore)
    {
        _workerBlockStore = workerBlockStore;
    }

    public Task Consume(ConsumeContext<FileCreatedEvent> context)
    {
        _workerBlockStore.Append(context.Message);
        return Task.CompletedTask;
    }
}
