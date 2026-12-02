using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Project.Contracts;
using Project.Contracts.ApiResponse;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Project.Api.Hosting;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddProjectApi(this IServiceCollection services, string title,
        Action<SwaggerGenOptions>? configureSwagger = null, string version = "v1")
    {
        services.AddApiCorrelation();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(version, new() { Title = title, Version = version });
            configureSwagger?.Invoke(options);
        });
        services.AddControllers().ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
                new UnprocessableEntityObjectResult(
                    ApiResponseFactory.FromModelState(context.ModelState));
        });

        return services;
    }
}
