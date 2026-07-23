using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskFlow.Notifier;

/// <summary>
/// Subscribes to taskflow-api's "taskflow.events" topic exchange and logs each
/// task.created / task.completed event it receives. Stands in for a real
/// notification/audit consumer in a small event-driven microservices setup.
/// </summary>
public class TaskEventsConsumer : BackgroundService
{
    private const string ExchangeName = "taskflow.events";
    private const string QueueName = "taskflow.notifier";

    private readonly ILogger<TaskEventsConsumer> _logger;
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private IModel? _channel;

    public TaskEventsConsumer(ILogger<TaskEventsConsumer> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var hostName = _configuration["RabbitMq:HostName"] ?? "localhost";
        var factory = new ConnectionFactory
        {
            HostName = hostName,
            Port = int.TryParse(_configuration["RabbitMq:Port"], out var port) ? port : 5672,
            UserName = _configuration["RabbitMq:UserName"] ?? "guest",
            Password = _configuration["RabbitMq:Password"] ?? "guest"
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(QueueName, ExchangeName, routingKey: "task.*");

        _logger.LogInformation(
            "Connected to RabbitMQ at {HostName}, listening on queue {QueueName} (routing key task.*)",
            hostName,
            QueueName);

        return base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_channel is null)
        {
            return Task.CompletedTask;
        }

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += (_, eventArgs) =>
        {
            var message = Encoding.UTF8.GetString(eventArgs.Body.ToArray());

            _logger.LogInformation(
                "Received event [{RoutingKey}]: {Message}",
                eventArgs.RoutingKey,
                message);

            // A real implementation would branch on eventArgs.RoutingKey here, e.g.:
            //   "task.created"   -> send a confirmation notification
            //   "task.completed" -> send a completion notification, update analytics

            _channel!.BasicAck(eventArgs.DeliveryTag, multiple: false);
        };

        _channel.BasicConsume(QueueName, autoAck: false, consumer);

        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}
