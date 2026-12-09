using System;
using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class AssistanceApplicationService
    {
        private readonly AssistanceCoordinator coordinator;

        public AssistanceApplicationService(AssistanceCoordinator coordinator)
        {
            this.coordinator = coordinator ??
                throw new ArgumentNullException(nameof(coordinator));
        }

        public IReadOnlyCollection<AssistanceRequest> Requests => coordinator.Requests;

        public event Action<AssistanceRequest> RequestChanged
        {
            add => coordinator.RequestChanged += value;
            remove => coordinator.RequestChanged -= value;
        }

        public AssistanceRequest GetPendingFor(TowerId targetTower)
        {
            return coordinator.GetPendingFor(targetTower);
        }

        public AssistanceRequest GetAcceptedFor(TowerId targetTower)
        {
            return coordinator.GetAcceptedFor(targetTower);
        }

        public AssistanceRequest Request(
            string requestId,
            TowerId requestingTower,
            TowerId targetTower,
            string incidentId
        )
        {
            return coordinator.Request(requestId, requestingTower, targetTower, incidentId);
        }

        public void Accept(string requestId, string unitId)
        {
            coordinator.Accept(requestId, unitId);
        }

        public void Complete(string requestId)
        {
            coordinator.Complete(requestId);
        }
    }
}
