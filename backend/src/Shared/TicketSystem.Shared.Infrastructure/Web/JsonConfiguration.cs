using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.DependencyInjection;

namespace TicketSystem.Shared.Infrastructure.Web;

public static class JsonConfiguration
{
    public static IMvcBuilder AddApiJson(this IMvcBuilder mvc)
    {
        mvc.AddJsonOptions(options => Apply(options.JsonSerializerOptions));
        mvc.Services.ConfigureHttpJsonOptions(options => Apply(options.SerializerOptions));
        return mvc;
    }

    private static void Apply(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.Converters.Add(new JsonStringEnumConverter());
    }
}
