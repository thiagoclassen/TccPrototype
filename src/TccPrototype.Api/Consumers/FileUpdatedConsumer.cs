using MassTransit;
using TccPrototype.Api.Services;
using TccPrototype.Domain.Events;

namespace TccPrototype.Api.Consumers;

public sealed class FileUpdatedConsumer : IConsumer<FileUpdatedEvent>
{
    private readonly WorkerBlockStore _workerBlockStore;

    public FileUpdatedConsumer(WorkerBlockStore workerBlockStore)
    {
        _workerBlockStore = workerBlockStore;
    }

    public Task Consume(ConsumeContext<FileUpdatedEvent> context)
    {
        _workerBlockStore.Append(context.Message);
        return Task.CompletedTask;
    }
}
