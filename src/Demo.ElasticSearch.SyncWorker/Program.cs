using Demo.ElasticSearch.SyncWorker;
using Demo.ElasticSearch.SyncWorker.Consumers;
using Demo.ElasticSearch.Infrastructure.Persistence;
using Demo.ElasticSearch.Search.Services;
using MassTransit;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Services.AddSerilog();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSearch(builder.Configuration);
builder.Services.AddMassTransit(configurator =>
{
    configurator.AddConsumer<RentalUpsertedConsumer>();
    configurator.AddConsumer<RentalDeletedConsumer>();
    configurator.AddConsumer<FullSyncRequestedConsumer>();

    configurator.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration.GetConnectionString("RabbitMq"));
        cfg.ReceiveEndpoint("rental-sync-events", endpoint =>
        {
            endpoint.ConfigureConsumer<RentalUpsertedConsumer>(context);
            endpoint.ConfigureConsumer<RentalDeletedConsumer>(context);
            endpoint.ConfigureConsumer<FullSyncRequestedConsumer>(context);
        });
    });
});

builder.Services.AddHostedService<SyncStartupService>();

var host = builder.Build();
host.Run();
