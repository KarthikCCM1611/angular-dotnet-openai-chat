using ChatBackend.Models;
using ChatBackend.Logging;
using ChatBackend.Services;
using ChatBackend.V2;
using ChatBackend.V3;
using ChatBackend.V3Ef;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddControllersWithViews();
builder.Services.AddHostedService<DailyChatAuditLogInitializer>();
builder.Services.AddV2Chat();
builder.Services.AddV3Chat(builder.Environment.IsDevelopment());
builder.Services.AddV3EfChat(builder.Configuration, builder.Environment.IsDevelopment());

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
    var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200"];
    options.AddPolicy("ChatUI", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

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
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
