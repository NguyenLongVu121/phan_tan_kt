using LibraryApi.Endpoints;
using LibraryApi.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IBookRepository, InMemoryBookRepository>();

var app = builder.Build();

app.MapBookEndpoints();

app.Logger.LogInformation("LibraryApi đang chạy với cấu hình môi trường: {Environment}", app.Environment.EnvironmentName);

app.Run();
