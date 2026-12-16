using ChatBackend.Models;
using ChatBackend.V2.Persistence;
using ChatBackend.V2.Services;
using Microsoft.Extensions.Options;

namespace ChatBackend.V2;

public static class V2ServiceCollectionExtensions
{
    public static IServiceCollection AddV2Chat(this IServiceCollection services)
    {
        services.AddSingleton<V2ConversationStore>();
        services.AddHttpClient<V2ChatService>((serviceProvider, client) =>
        {
            var options = serviceProvider
                .GetRequiredService<IOptions<OpenAIOptions>>()
                .Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(100);
        });

        return services;
    }
}
