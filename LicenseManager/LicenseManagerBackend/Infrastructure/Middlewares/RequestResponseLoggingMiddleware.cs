using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System;

namespace LicenseManagerBackend.Infrastructure.Middlewares
{
    public class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

        public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Log Request
            var request = context.Request;
            
            var path = request.Path.Value?.ToLowerInvariant() ?? string.Empty;
            var isSensitive = path.Contains("/api/auth/login") || 
                              path.Contains("/api/auth/reset-password") ||
                              path.Contains("/api/mail/smtp-settings");

            var requestBody = isSensitive ? "[REDACTED FOR SECURITY]" : await ReadRequestBody(request);

            _logger.LogInformation(
                "HTTP {RequestMethod} {RequestPath} initiated. QueryString: {QueryString} RequestBody: {RequestBody}",
                request.Method,
                request.Path,
                request.QueryString.ToString(),
                requestBody);

            // Copy original response body stream
            var originalBodyStream = context.Response.Body;

            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            var sw = Stopwatch.StartNew();

            try
            {
                // Continue down the Middleware pipeline, eventually returning to this class
                await _next(context);

                sw.Stop();

                // Log Response
                var response = context.Response;
                var responseBodyText = isSensitive ? "[REDACTED FOR SECURITY]" : await ReadResponseBody(response);

                _logger.LogInformation(
                    "HTTP {RequestMethod} {RequestPath} completed in {ElapsedMilliseconds}ms with status {StatusCode}. ResponseBody: {ResponseBody}",
                    request.Method,
                    request.Path,
                    sw.ElapsedMilliseconds,
                    response.StatusCode,
                    responseBodyText);

                // Ensure the stream is at the beginning before copying it back to the client
                responseBody.Seek(0, SeekOrigin.Begin);
                await responseBody.CopyToAsync(originalBodyStream);
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex, "HTTP {RequestMethod} {RequestPath} failed in {ElapsedMilliseconds}ms", request.Method, request.Path, sw.ElapsedMilliseconds);
                throw;
            }
            finally
            {
                // Restore the original stream just in case it wasn't done
                context.Response.Body = originalBodyStream;
            }
        }

        private async Task<string> ReadRequestBody(HttpRequest request)
        {
            request.EnableBuffering();

            using var streamReader = new StreamReader(request.Body, Encoding.UTF8, true, 1024, true);
            var buffer = new char[2048];
            var bytesRead = await streamReader.ReadAsync(buffer, 0, buffer.Length);
            var bodyAsText = new string(buffer, 0, bytesRead);

            if (bytesRead == buffer.Length)
            {
                bodyAsText += "... [TRUNCATED]";
            }
            
            // Reset the stream position so the next middleware can read it
            request.Body.Position = 0;

            return bodyAsText;
        }

        private async Task<string> ReadResponseBody(HttpResponse response)
        {
            response.Body.Seek(0, SeekOrigin.Begin);

            using var streamReader = new StreamReader(response.Body, Encoding.UTF8, true, 1024, true);
            var buffer = new char[2048];
            var bytesRead = await streamReader.ReadAsync(buffer, 0, buffer.Length);
            var text = new string(buffer, 0, bytesRead);

            if (bytesRead == buffer.Length)
            {
                text += "... [TRUNCATED]";
            }

            // Reset the stream position so the response can be sent to the client
            response.Body.Seek(0, SeekOrigin.Begin);

            return text;
        }
    }
}
