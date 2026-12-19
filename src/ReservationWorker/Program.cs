using ReservationWorker;
using ReservationWorker.Messaging;
using ReservationWorker.Processing;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<ReservationProcessor>();
builder.Services.AddHostedService<ReservationWorkerService>();

var host = builder.Build();
host.Run();
