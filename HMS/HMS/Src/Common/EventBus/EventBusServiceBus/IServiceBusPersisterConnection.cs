using Microsoft.Azure.ServiceBus;

namespace Common.EventBus.EventBusServiceBus
{
    public interface IServiceBusPersisterConnection
    {
        ServiceBusConnectionStringBuilder ServiceBusConnectionStringBuilder { get; }

        ITopicClient CreateModel();
    }
}