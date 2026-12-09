using System;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public enum DispatchCommandType
    {
        ReportIncident,
        AssignUnit,
        ResolveIncident,
        RequestAssistance,
        AcceptAssistance,
        CompleteAssistance
    }

    public sealed class DispatchCommand
    {
        public DispatchCommandType Type { get; }
        public string Id { get; }
        public string RelatedId { get; }
        public string SectorId { get; }
        public TowerId Tower { get; }
        public TowerId TargetTower { get; }
        public IncidentType IncidentType { get; }

        public DispatchCommand(
            DispatchCommandType type,
            string id,
            string relatedId,
            string sectorId,
            TowerId tower,
            TowerId targetTower,
            IncidentType incidentType
        )
        {
            Type = type;
            Id = id;
            RelatedId = relatedId;
            SectorId = sectorId;
            Tower = tower;
            TargetTower = targetTower;
            IncidentType = incidentType;
        }
    }

    public sealed class CommandExecutionResult
    {
        public bool Succeeded { get; }
        public string Value { get; }
        public string Error { get; }

        private CommandExecutionResult(bool succeeded, string value, string error)
        {
            Succeeded = succeeded;
            Value = value ?? string.Empty;
            Error = error ?? string.Empty;
        }

        public static CommandExecutionResult Success(string value = "")
        {
            return new CommandExecutionResult(true, value, "");
        }

        public static CommandExecutionResult Failure(string error)
        {
            return new CommandExecutionResult(false, "", error);
        }
    }

    public sealed class DispatchCommandProcessor
    {
        private readonly IncidentApplicationService incidents;
        private readonly AssistanceCoordinator assistance;

        public DispatchCommandProcessor(
            IncidentApplicationService incidents,
            AssistanceCoordinator assistance
        )
        {
            this.incidents = incidents ??
                throw new ArgumentNullException(nameof(incidents));
            this.assistance = assistance ??
                throw new ArgumentNullException(nameof(assistance));
        }

        public CommandExecutionResult Execute(DispatchCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            try
            {
                switch (command.Type)
                {
                    case DispatchCommandType.ReportIncident:
                        incidents.ReportFromTower(
                            command.Tower,
                            command.Id,
                            command.SectorId,
                            command.IncidentType
                        );
                        return CommandExecutionResult.Success(command.Id);

                    case DispatchCommandType.AssignUnit:
                        return CommandExecutionResult.Success(
                            incidents.AssignNextAvailableUnit(command.Tower, command.RelatedId)
                        );

                    case DispatchCommandType.ResolveIncident:
                        incidents.Resolve(command.Id);
                        return CommandExecutionResult.Success(command.Id);

                    case DispatchCommandType.RequestAssistance:
                        assistance.Request(
                            command.Id,
                            command.Tower,
                            command.TargetTower,
                            command.RelatedId
                        );
                        return CommandExecutionResult.Success(command.Id);

                    case DispatchCommandType.AcceptAssistance:
                        assistance.Accept(command.Id, command.RelatedId);
                        return CommandExecutionResult.Success(command.Id);

                    case DispatchCommandType.CompleteAssistance:
                        assistance.Complete(command.Id);
                        return CommandExecutionResult.Success(command.Id);

                    default:
                        return CommandExecutionResult.Failure("Unsupported command type.");
                }
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is InvalidOperationException ||
                exception is System.Collections.Generic.KeyNotFoundException
            )
            {
                return CommandExecutionResult.Failure(exception.Message);
            }
        }
    }
}
