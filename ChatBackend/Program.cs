using ChatBackend.Models;
using ChatBackend.Logging;
using ChatBackend.Services;
using ChatBackend.V2;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddHostedService<DailyChatAuditLogInitializer>();
builder.Services.AddV2Chat();

builder.Services.Configure<OpenAIOptions>(
    builder.Configuration.GetSection(OpenAIOptions.SectionName));

builder.Services.AddHttpClient<IChatService, ChatService>((serviceProvider, client) =>
{
    var options = serviceProvider
        .GetRequiredService<IOptions<OpenAIOptions>>()
        .Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(100);
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("ChatUI", policy =>
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUi(settings =>
    {
        settings.Path = "/swagger";
        settings.DocumentPath = "/openapi/v1.json";
    });
}

app.UseHttpsRedirection();
app.UseCors("ChatUI");
app.UseMiddleware<ChatRequestAuditMiddleware>();
app.MapControllers();

app.Run();
