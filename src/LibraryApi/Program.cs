using System.Text.Json.Serialization;
using LibraryApi.Data;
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

builder.Services.AddSingleton<IBookRepository, SqliteBookRepository>();
builder.Services.AddSingleton<IReservationRepository, SqliteReservationRepository>();
builder.Services.AddSingleton<IReservationPublisher, RabbitMqReservationPublisher>();

var app = builder.Build();

var connectionString = app.Configuration.GetConnectionString("LibraryDb")
    ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:LibraryDb.");
await SqliteDbInitializer.InitializeAsync(connectionString);

app.MapBookEndpoints();
app.MapReservationEndpoints();

app.Logger.LogInformation("LibraryApi đang chạy với cấu hình môi trường: {Environment}", app.Environment.EnvironmentName);

app.Run();
