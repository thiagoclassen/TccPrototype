using System.Net;

namespace TccPrototype.Api.Services;

public sealed class RelayHttpResponseResult : IResult
{
    private readonly HttpStatusCode _statusCode;
    private readonly string? _contentType;
    private readonly byte[] _body;

    public RelayHttpResponseResult(HttpStatusCode statusCode, string? contentType, byte[] body)
    {
        _statusCode = statusCode;
        _contentType = contentType;
        _body = body;
    }

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = (int)_statusCode;

        if (!string.IsNullOrWhiteSpace(_contentType))
        {
            httpContext.Response.ContentType = _contentType;
        }

        if (_body.Length > 0)
        {
            await httpContext.Response.Body.WriteAsync(_body);
        }
    }
}
