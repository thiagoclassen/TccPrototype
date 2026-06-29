using MassTransit;
using TccPrototype.Api.Services;
using TccPrototype.Domain.Events;

namespace TccPrototype.Api.Consumers;

public sealed class BlockSealedConsumer : IConsumer<BlockSealedEvent>
{
    private readonly WorkerBlockStore _workerBlockStore;

    public BlockSealedConsumer(WorkerBlockStore workerBlockStore)
    {
        _workerBlockStore = workerBlockStore;
    }

    public Task Consume(ConsumeContext<BlockSealedEvent> context)
    {
        _workerBlockStore.ApplySealedBlock(
            context.Message.BlockNumber,
            context.Message.BlockHash,
            context.Message.SealedAt);

        return Task.CompletedTask;
    }
}
