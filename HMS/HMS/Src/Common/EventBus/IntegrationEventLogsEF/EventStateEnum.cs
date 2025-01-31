using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Common.EventBus.IntegrationEventLogsEF
{
    public enum EventState
    {
        NotPublished = 0,
        InProgress = 1,
        Published = 2,
        PublishedFailed = 3
    }
}