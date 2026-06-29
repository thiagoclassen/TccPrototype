using System.Net.Http.Json;
using System.Net.Http.Headers;
using TccPrototype.Domain.Entities;

namespace TccPrototype.Api.Services;

public sealed class CentralNodeClient
{
    private readonly HttpClient _httpClient;

    public CentralNodeClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IResult> ProxyJsonAsync(string relativeUrl, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(relativeUrl, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Results.StatusCode((int)response.StatusCode);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return Results.Text(body, "application/json");
    }

    public async Task<IResult> ProxyFileAsync(string relativeUrl, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(relativeUrl, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Results.StatusCode((int)response.StatusCode);
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? "download.bin";

        return Results.File(bytes, contentType, fileName);
    }

    public Task<IResult> ForwardFileAsync(
        HttpMethod method,
        string relativeUrl,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        return ForwardContentAsync(method, relativeUrl, file, cancellationToken);
    }

    public Task<IResult> ForwardEmptyAsync(
        HttpMethod method,
        string relativeUrl,
        CancellationToken cancellationToken = default)
    {
        return ForwardContentAsync(method, relativeUrl, null, cancellationToken);
    }

    public async Task<bool> ChecksumExistsAsync(string checksum, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<bool?>(
            $"/internal/files/checksum-exists?checksum={Uri.EscapeDataString(checksum)}",
            cancellationToken);

        return response ?? false;
    }

    public async Task<int?> GetLatestVersionAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"/internal/files/{fileId}/latest", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var latestFile = await response.Content.ReadFromJsonAsync<LatestFileVersionResponse>(cancellationToken: cancellationToken);
        return latestFile?.Version;
    }

    public async Task<OpenBlock?> GetCurrentBlockAsync(CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<OpenBlock>("/blocks/current", cancellationToken);
    }

    private async Task<IResult> ForwardContentAsync(
        HttpMethod method,
        string relativeUrl,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, relativeUrl);

        if (file is not null)
        {
            await using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream, cancellationToken);

            var multipart = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(memoryStream.ToArray());
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType ?? "application/octet-stream");
            multipart.Add(fileContent, "file", file.FileName);
            request.Content = multipart;
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.ToString();
        return new RelayHttpResponseResult(response.StatusCode, contentType, body);
    }

    private sealed record LatestFileVersionResponse(Guid FileId, int Version);
}
