using TaskFlow.Notifier;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<TaskEventsConsumer>();

var host = builder.Build();
host.Run();
