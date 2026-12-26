using Microsoft.AspNetCore.Http.Extensions;
using System.Text.Json;

namespace Battle.Api;

internal sealed class ClusterGateway(IHttpClientFactory clients, string directory)
{
    internal const int MaxBodyBytes = 1024 * 1024;
    private static readonly string[] HopHeaders =
        ["Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization",
         "TE", "Trailer", "Transfer-Encoding", "Upgrade", "Host", "Content-Length", "X-Battle-Upstream"];
    private readonly MatchNode _routing = new(clusterDirectory: directory);
    private int _next;

    public async Task Forward(HttpContext context)
    {
        var request = context.Request;
        if (request.Path.StartsWithSegments("/admin"))
        {
            context.Response.StatusCode = 404;
            return;
        }

        var path = request.Path.Value?.TrimEnd('/');
        var matchPath = request.Path.StartsWithSegments("/games", out var suffix) &&
            Guid.TryParse(suffix.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(), out _);
        var legacy = string.Equals(path, "/api/gateway", StringComparison.OrdinalIgnoreCase);

        using var buffer = new MemoryStream();
        try { await request.Body.CopyToAsync(buffer, context.RequestAborted); }
        catch (BadHttpRequestException error) when (error.StatusCode == 413)
        {
            context.Response.StatusCode = 413;
            return;
        }
        var body = buffer.ToArray();
        var port = legacy && ReadGameId(body) is Guid id ? MatchPort(id) : PickPort(request, path);
        using var client = clients.CreateClient("battle-nodes");
        try
        {
            using var response = await Send(client, request, port, body);
            if ((matchPath || legacy) && (int)response.StatusCode == 421)
            {
                port = port == 5081 ? 5082 : 5081;
                using var redirected = await Send(client, request, port, body);
                await Reply(context, redirected, port);
                return;
            }
            await Reply(context, response, port);
        }
        catch (HttpRequestException) when (!context.Response.HasStarted)
        {
            context.Response.StatusCode = 503;
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested && !context.Response.HasStarted)
        {
            context.Response.StatusCode = 504;
        }
    }

    private int PickPort(HttpRequest request, string? path)
    {
        if (HttpMethods.IsPost(request.Method) && string.Equals(path, "/games", StringComparison.OrdinalIgnoreCase))
            return (Interlocked.Increment(ref _next) & 1) == 1 ? 5081 : 5082;

        if (request.Path.StartsWithSegments("/games", out var suffix) &&
            Guid.TryParse(suffix.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(), out var id))
            return MatchPort(id);

        return 5081;
    }

    private int MatchPort(Guid id) => _routing.Owner(id) == "b" ? 5082 : 5081;

    private static Guid? ReadGameId(byte[] body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var field in json.RootElement.EnumerateObject())
                    if (field.Name.Equals("gameId", StringComparison.OrdinalIgnoreCase) &&
                        field.Value.ValueKind == JsonValueKind.String && field.Value.TryGetGuid(out var id))
                        return id;
        }
        catch (JsonException) { }
        return null;
    }

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpRequest request, int port, byte[] body)
    {
        // The destination is always a known loopback node.
        var target = new Uri($"http://127.0.0.1:{port}{request.GetEncodedPathAndQuery()}");
        using var message = new HttpRequestMessage(new HttpMethod(request.Method), target);
        if (body.Length > 0 || request.ContentLength.HasValue)
            message.Content = new ByteArrayContent(body);

        var excluded = Excluded(request.Headers.Connection.ToString());
        foreach (var header in request.Headers)
        {
            if (!excluded.Contains(header.Key) && !message.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                message.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
        }
        return await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, request.HttpContext.RequestAborted);
    }

    private static async Task Reply(HttpContext context, HttpResponseMessage response, int port)
    {
        context.Response.StatusCode = (int)response.StatusCode;
        var excluded = Excluded(string.Join(",", response.Headers.Connection));
        foreach (var header in response.Headers.Concat(response.Content.Headers))
            if (!excluded.Contains(header.Key))
                context.Response.Headers[header.Key] = header.Value.ToArray();

        context.Response.Headers["X-Battle-Upstream"] = $"127.0.0.1:{port}";
        await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
    }

    private static HashSet<string> Excluded(string connection) =>
        new(HopHeaders.Concat(connection.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)),
            StringComparer.OrdinalIgnoreCase);
}
