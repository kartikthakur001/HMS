using RabbitMQ.Client;

namespace Common.EventBus.EventBusRabbitMQ
{
    public interface IRabbitMQPersistentConnection  : IDisposable
    {
        bool IsConnected { get; }

        bool TryConnect();

        IModel CreateModel();
    }
}