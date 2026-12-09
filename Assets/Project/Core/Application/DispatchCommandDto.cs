#nullable enable

using System;
using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    [Serializable]
    public sealed class DispatchCommandDto
    {
        public int ProtocolVersion = 1;
        public long Sequence;
        public string CommandId = string.Empty;
        public DispatchCommandType Type;
        public string Id = string.Empty;
        public string RelatedId = string.Empty;
        public string SectorId = string.Empty;
        public TowerId Tower;
        public TowerId TargetTower;
        public IncidentType IncidentType;

        public DispatchCommand ToCommand()
        {
            return new DispatchCommand(
                Type,
                Id,
                RelatedId,
                SectorId,
                Tower,
                TargetTower,
                IncidentType
            );
        }
    }

    [Serializable]
    public sealed class CommandExecutionResultDto
    {
        public bool Succeeded;
        public string Value = string.Empty;
        public string Error = string.Empty;

        public static CommandExecutionResultDto FromResult(
            CommandExecutionResult result
        )
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            return new CommandExecutionResultDto
            {
                Succeeded = result.Succeeded,
                Value = result.Value,
                Error = result.Error
            };
        }
    }

    public sealed class DispatchCommandGateway
    {
        private readonly DispatchCommandProcessor processor;
        private readonly Dictionary<string, CommandExecutionResultDto> processedCommands =
            new Dictionary<string, CommandExecutionResultDto>();
        private readonly Queue<string> processedCommandOrder = new Queue<string>();
        private readonly int maxProcessedCommands;
        private readonly int expectedProtocolVersion;
        private readonly Dictionary<TowerId, long> lastSequences =
            new Dictionary<TowerId, long>();

        public DispatchCommandGateway(
            DispatchCommandProcessor processor,
            int maxProcessedCommands = 1024,
            int expectedProtocolVersion = 1
        )
        {
            this.processor = processor ??
                throw new ArgumentNullException(nameof(processor));

            if (maxProcessedCommands <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxProcessedCommands));
            }

            this.maxProcessedCommands = maxProcessedCommands;

            if (expectedProtocolVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(expectedProtocolVersion));
            }

            this.expectedProtocolVersion = expectedProtocolVersion;
        }

        public CommandExecutionResultDto Execute(DispatchCommandDto dto)
        {
            return ExecuteInternal(dto, null);
        }

        public CommandExecutionResultDto ExecuteAuthenticated(
            DispatchCommandDto dto,
            TowerId authenticatedTower
        )
        {
            return ExecuteInternal(dto, authenticatedTower);
        }

        public CommandExecutionResultDto ExecuteAuthenticated(
            DispatchCommandDto dto,
            TowerId authenticatedTower,
            TimeSpan serverTime,
            CommandRateLimiter rateLimiter
        )
        {
            if (rateLimiter == null)
            {
                throw new ArgumentNullException(nameof(rateLimiter));
            }

            if (!rateLimiter.TryConsume(authenticatedTower, serverTime))
            {
                return CommandExecutionResultDto.FromResult(
                    CommandExecutionResult.Failure("Command rate limit exceeded.")
                );
            }

            return ExecuteInternal(dto, authenticatedTower);
        }

        private CommandExecutionResultDto ExecuteInternal(
            DispatchCommandDto dto,
            TowerId? authenticatedTower
        )
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            if (dto.ProtocolVersion != expectedProtocolVersion)
            {
                return CommandExecutionResultDto.FromResult(
                    CommandExecutionResult.Failure(
                        "Unsupported command protocol version."
                    )
                );
            }

            var validationError = DispatchCommandValidator.Validate(dto);
            if (!string.IsNullOrEmpty(validationError))
            {
                var failure = CommandExecutionResultDto.FromResult(
                    CommandExecutionResult.Failure(validationError)
                );
                return failure;
            }

            if (authenticatedTower.HasValue && dto.Tower != authenticatedTower.Value)
            {
                return CommandExecutionResultDto.FromResult(
                    CommandExecutionResult.Failure(
                        "The command tower does not match the authenticated tower."
                    )
                );
            }

            if (processedCommands.TryGetValue(dto.CommandId, out var previousResult))
            {
                return previousResult;
            }

            if (authenticatedTower.HasValue)
            {
                if (dto.Sequence <= 0)
                {
                    return CommandExecutionResultDto.FromResult(
                        CommandExecutionResult.Failure(
                            "A positive command sequence is required."
                        )
                    );
                }

                if (lastSequences.TryGetValue(authenticatedTower.Value, out var lastSequence) &&
                    dto.Sequence <= lastSequence)
                {
                    return CommandExecutionResultDto.FromResult(
                        CommandExecutionResult.Failure(
                            "The command sequence is stale."
                        )
                    );
                }

                lastSequences[authenticatedTower.Value] = dto.Sequence;
            }

            var result = CommandExecutionResultDto.FromResult(
                processor.Execute(dto.ToCommand())
            );
            StoreResult(dto.CommandId, result);
            return result;
        }

        private void StoreResult(string commandId, CommandExecutionResultDto result)
        {
            if (processedCommands.Count >= maxProcessedCommands)
            {
                processedCommands.Remove(processedCommandOrder.Dequeue());
            }

            processedCommands[commandId] = result;
            processedCommandOrder.Enqueue(commandId);
        }
    }

    public static class DispatchCommandValidator
    {
        public static string? Validate(DispatchCommandDto dto)
        {
            if (dto == null)
            {
                return "Command payload is required.";
            }

            var commandIdError = ValidateRequired(dto.CommandId, "Command id");
            if (commandIdError != null)
            {
                return commandIdError;
            }

            if (!Enum.IsDefined(typeof(DispatchCommandType), dto.Type))
            {
                return "Unsupported command type.";
            }

            if (!Enum.IsDefined(typeof(TowerId), dto.Tower) ||
                !Enum.IsDefined(typeof(TowerId), dto.TargetTower))
            {
                return "Unsupported tower.";
            }

            switch (dto.Type)
            {
                case DispatchCommandType.ReportIncident:
                    return ValidateRequired(dto.Id, "Incident id") ??
                        ValidateRequired(dto.SectorId, "Sector id") ??
                        ValidateIncidentType(dto.IncidentType);

                case DispatchCommandType.AssignUnit:
                    return ValidateRequired(dto.RelatedId, "Unit id");

                case DispatchCommandType.ResolveIncident:
                    return ValidateRequired(dto.Id, "Incident id");

                case DispatchCommandType.RequestAssistance:
                    return ValidateRequired(dto.Id, "Request id") ??
                        ValidateRequired(dto.RelatedId, "Incident id");

                case DispatchCommandType.AcceptAssistance:
                    return ValidateRequired(dto.Id, "Request id") ??
                        ValidateRequired(dto.RelatedId, "Unit id");

                case DispatchCommandType.CompleteAssistance:
                    return ValidateRequired(dto.Id, "Request id");

                default:
                    return "Unsupported command type.";
            }
        }

        private static string? ValidateRequired(string value, string fieldName)
        {
            return string.IsNullOrWhiteSpace(value)
                ? fieldName + " is required."
                : null;
        }

        private static string? ValidateIncidentType(IncidentType type)
        {
            return Enum.IsDefined(typeof(IncidentType), type)
                ? null
                : "Unsupported incident type.";
        }
    }
}
