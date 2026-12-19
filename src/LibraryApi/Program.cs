using System.Text.Json.Serialization;
using LibraryApi.Endpoints;
using LibraryApi.Messaging;
using LibraryApi.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<IBookRepository, InMemoryBookRepository>();
builder.Services.AddSingleton<IReservationRepository, InMemoryReservationRepository>();
builder.Services.AddSingleton<IReservationPublisher, RabbitMqReservationPublisher>();

var app = builder.Build();

app.MapBookEndpoints();
app.MapReservationEndpoints();

app.Logger.LogInformation("LibraryApi đang chạy với cấu hình môi trường: {Environment}", app.Environment.EnvironmentName);

app.Run();
