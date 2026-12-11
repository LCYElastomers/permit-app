using Microsoft.EntityFrameworkCore;
using PermitControl.EquipmentConnector;
using PermitControl.Infrastructure;
using PermitControl.Infrastructure.Persistence;

var builder = Host.CreateApplicationBuilder(args);

var connection = PermitDatabaseSettings.ConnectionString(builder.Configuration)
    ?? throw new InvalidOperationException("PostgreSQL connection is required for the equipment connector.");

builder.Services.AddDbContext<PermitDbContext>(options => options.UseNpgsql(connection));
builder.Services.AddSingleton<WmsEquipmentReader>();
builder.Services.AddHostedService<EquipmentSyncWorker>();

var host = builder.Build();
host.Run();
