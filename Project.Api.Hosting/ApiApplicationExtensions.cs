using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NB.Omc.Cubo.Contracts;
using Project.Contracts;

namespace Project.Api.Hosting;

public static class ApiApplicationExtensions
{
    public static WebApplication UseProjectApi(this WebApplication app, string title, string version = "v1")
    {
        app.UseExceptionHandler(errorApp =>
            errorApp.Run(context => WriteUnexpectedErrorAsync(context, app.Logger)));
        app.UseSwagger();
        app.UseSwaggerUI(options =>
            options.SwaggerEndpoint($"./{version}/swagger.json", $"{title} {version}"));
        app.MapControllers();

        return app;
    }

    private static async Task WriteUnexpectedErrorAsync(HttpContext context, ILogger logger)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        logger.LogError(exception, "Unexpected error while handling the request.");

        var response = ApiResponseFactory.Failure<object?>(
            "INTERNAL_ERROR", "An unexpected error occurred.", ApiErrorTypes.Technical);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.Headers[ApiResponseFactory.CorrelationHeader] = response.Meta.CorrelationId;
        await context.Response.WriteAsJsonAsync(response);
    }
}
