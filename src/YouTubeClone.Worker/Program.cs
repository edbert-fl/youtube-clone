using YouTubeClone.Application;
using YouTubeClone.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<YouTubeClone.Worker.Worker>();

var host = builder.Build();
host.Run();
