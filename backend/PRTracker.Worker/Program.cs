using PRTracker.Infrastructure;
using PRTracker.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddPrTrackerPersistence(builder.Configuration);
builder.Services.AddPrTrackerKafka(builder.Configuration);
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
