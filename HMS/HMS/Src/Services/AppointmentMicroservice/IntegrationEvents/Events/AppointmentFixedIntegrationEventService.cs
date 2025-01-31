using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using Common.EventBus.EventBus.Abstractions;
using Common.EventBus.EventBus.Events;
using Common.EventBus.IntegrationEventLogsEF;
using Common.EventBus.IntegrationEventLogsEF.Services;
using Microsoft.EntityFrameworkCore;

namespace AppointmentMicroservice.IntegrationEvents.Events
{
    public class AppointmentFixedIntegrationEventService : IAppointmentFixedIntegrationEventService
    {
        private readonly Func<DbConnection, IIntegrationEventLogService> _integrationEventLogServiceFactory;
        private readonly IEventBus _eventBus;
        private readonly DbContext _orderingContext;
        private readonly IIntegrationEventLogService _eventLogService;
        private readonly ILogger<AppointmentFixedIntegrationEventService> _logger;

        public AppointmentFixedIntegrationEventService(IEventBus eventBus,
            DbContext orderingContext,
            IntegrationEventLogContext eventLogContext,
            Func<DbConnection, IIntegrationEventLogService> integrationEventLogServiceFactory,
            ILogger<AppointmentFixedIntegrationEventService> logger)
        {
             _orderingContext = orderingContext ?? throw new ArgumentNullException(nameof(orderingContext));
            _integrationEventLogServiceFactory = integrationEventLogServiceFactory ?? throw new ArgumentNullException(nameof(integrationEventLogServiceFactory));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _eventLogService = _integrationEventLogServiceFactory(_orderingContext);
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        }
        public Task AddAndSaveEventAsync(IntegrationEvent evt)
        {
            throw new NotImplementedException();
        }

        public Task PublishEventsThroughEventBusAsync(Guid transactionId)
        {
            throw new NotImplementedException();
        }
    }
}