using System;
using System.Collections.Generic;

namespace TheLastWatch.Core.Domain
{
    public enum ShiftOutcomeStatus
    {
        InProgress,
        Success,
        Failed
    }

    public sealed class ShiftOutcome
    {
        public ShiftOutcomeStatus Status { get; }
        public int Score { get; }
        public int ResolvedIncidents { get; }
        public int UnresolvedIncidents { get; }
        public int EscalatedIncidents { get; }

        public ShiftOutcome(
            ShiftOutcomeStatus status,
            int score,
            int resolvedIncidents,
            int unresolvedIncidents,
            int escalatedIncidents
        )
        {
            Status = status;
            Score = Math.Max(0, score);
            ResolvedIncidents = resolvedIncidents;
            UnresolvedIncidents = unresolvedIncidents;
            EscalatedIncidents = escalatedIncidents;
        }
    }

    public static class ShiftOutcomeEvaluator
    {
        public const int PointsPerEscalation = 25;

        public static ShiftOutcome Evaluate(
            GameSession session,
            IReadOnlyCollection<Incident> incidents
        )
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (incidents == null) throw new ArgumentNullException(nameof(incidents));

            var resolved = 0;
            var unresolved = 0;
            var escalated = 0;
            foreach (var incident in incidents)
            {
                if (incident.Status == IncidentStatus.Resolved)
                {
                    resolved++;
                }
                else
                {
                    unresolved++;
                }

                if (incident.WasEscalated)
                {
                    escalated++;
                }
            }

            var status = session.State != GameSessionState.Finished
                ? ShiftOutcomeStatus.InProgress
                : unresolved == 0
                    ? ShiftOutcomeStatus.Success
                    : ShiftOutcomeStatus.Failed;
            var score = resolved * 100 - escalated * PointsPerEscalation;
            return new ShiftOutcome(status, score, resolved, unresolved, escalated);
        }
    }
}
