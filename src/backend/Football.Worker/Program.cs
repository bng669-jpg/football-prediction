using Football.Infrastructure;
using Football.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<IngestionWorker>();

var host = builder.Build();
host.Run();
