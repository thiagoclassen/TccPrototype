using TccPrototype.Api.Services;

namespace TccPrototype.Api.Endpoints;

public static class BlocksEndpoints
{
    public static IEndpointRouteBuilder MapBlocksEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/blocks").DisableAntiforgery();

        group.MapGet("/current", GetCurrentBlockAsync);
        group.MapGet("/chain", GetChainAsync);
        group.MapGet("/chain/validate", ValidateChainAsync);
        group.MapGet("/{blockNumber:int}", GetBlockAsync);
        group.MapPost("/seal", SealBlockAsync);

        return endpoints;
    }

    private static IResult GetCurrentBlockAsync(WorkerBlockStore workerBlockStore)
    {
        return Results.Ok(workerBlockStore.GetCurrentBlock());
    }

    private static async Task<IResult> GetChainAsync(
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ProxyJsonAsync("/blocks/chain", cancellationToken);
    }

    private static async Task<IResult> ValidateChainAsync(
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ProxyJsonAsync("/blocks/chain/validate", cancellationToken);
    }

    private static async Task<IResult> GetBlockAsync(
        int blockNumber,
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ProxyJsonAsync($"/blocks/{blockNumber}", cancellationToken);
    }

    private static async Task<IResult> SealBlockAsync(
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ForwardEmptyAsync(HttpMethod.Post, "/blocks/seal", cancellationToken);
    }
}
