using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Cohesio.BuildingBlocks.Presentation.Filters;

/// <summary>
/// Writes a previously completed <see cref="StoredIdempotentHttpResponse"/> directly to the HTTP response
/// preserving original status code, optional <c>Location</c> header, and UTF-8 JSON body.
/// </summary>
internal sealed class ReplayedIdempotentResult(StoredIdempotentHttpResponse stored) : IResult
{
    /// <inheritdoc />
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = stored.StatusCode;

        if (!string.IsNullOrWhiteSpace(stored.Location))
            httpContext.Response.Headers.Location = stored.Location;

        if (!string.IsNullOrWhiteSpace(stored.BodyJson))
        {
            httpContext.Response.ContentType = "application/json; charset=utf-8";
            await httpContext.Response.WriteAsync(stored.BodyJson, Encoding.UTF8, httpContext.RequestAborted);
        }
    }
}
