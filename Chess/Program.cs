using Microsoft.AspNetCore.HttpOverrides;

namespace Chess;

using Hubs;
using Services;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
        builder.Services.AddOpenApi();
        builder.Services.AddSignalR();
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
                policy.AllowAnyHeader()
                    .AllowAnyMethod()
                    .SetIsOriginAllowed(_ => true)
                    .AllowCredentials());
        });
        builder.Services.AddSingleton<GameStore>();

        var app = builder.Build();
        
        var forwardedOptions = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        };

        forwardedOptions.KnownIPNetworks.Clear();
        forwardedOptions.KnownProxies.Clear();
        
        app.UseForwardedHeaders(forwardedOptions);
        
        if (app.Environment.IsDevelopment()) app.MapOpenApi();

        app.UseCors();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapControllers();
        app.MapHub<GameHub>("/hubs/game");
        app.MapFallbackToFile("/g/{*path}", "index.html");

        app.Run();
    }
}