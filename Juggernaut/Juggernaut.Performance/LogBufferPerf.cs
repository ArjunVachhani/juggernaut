using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Juggernaut.Performance;

internal class LogBufferPerf
{
    public static void Run(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        builder.Services.AddSerilog(logger =>
            logger.Enrich.WithThreadName()
            .Enrich.WithThreadId()
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss.fff} {Level:u3}] [{ThreadName}:{ThreadId}] {Message:lj}{NewLine}{Exception}"));
        builder.Services.AddHostedService<LogBufferPerfHostedService>();
        IHost host = builder.Build();
        host.Run();
    }
}
