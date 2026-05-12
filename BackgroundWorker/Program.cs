using BackgroundWorker;
using BackgroundWorker.Services;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((_, services) =>
    {
        services.AddScoped<PdfRepository>();
        services.AddSingleton<IPdfTextExtractor, PdfTextExtractor>();
        services.AddHostedService<PdfProcessingWorker>();
    })
    .Build();

await host.RunAsync();