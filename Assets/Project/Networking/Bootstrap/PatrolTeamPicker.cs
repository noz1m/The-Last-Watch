using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed class PatrolTeamPicker : MonoBehaviour
    {
        [SerializeField] private Text heading;
        [SerializeField] private Button[] rows;

        private readonly Dictionary<(TowerId, PatrolUnitType), string> preferred = new();
        private PatrolUnit[] towerRoster = Array.Empty<PatrolUnit>();
        private UnityAction[] clickActions;
        private Text[] captions;
        private Action refresh;
        private TowerId? currentTower;

        internal void Bind(Action refreshPanel)
        {
            refresh = refreshPanel;
            captions = new Text[rows.Length];
            clickActions = new UnityAction[rows.Length];
            for (var index = 0; index < rows.Length; index++)
            {
                var row = index;
                captions[index] = rows[index].GetComponentInChildren<Text>(true);
                clickActions[index] = () => Pick(row);
                rows[index].onClick.AddListener(clickActions[index]);
            }
        }

        private void OnDestroy()
        {
            if (clickActions == null) return;
            for (var index = 0; index < rows.Length; index++)
            {
                if (rows[index] != null) rows[index].onClick.RemoveListener(clickActions[index]);
            }
        }

        internal string PreferredId(TowerId tower, PatrolUnitType type)
            => preferred.TryGetValue((tower, type), out var id) ? id : null;

        internal void Refresh(PatrolRoster roster, TowerId tower, Func<string, string> assignmentSector)
        {
            if (currentTower != tower)
            {
                currentTower = tower;
                towerRoster = roster.Units.Where(unit => unit.Owner == tower)
                    .OrderBy(unit => unit.Id, StringComparer.Ordinal).ToArray();
            }
            heading.SetLocalized(tower == TowerId.North ? "⟦patrolTeamPicker.tower_a_teams⟧" : "⟦patrolTeamPicker.tower_b_teams⟧");
            for (var index = 0; index < rows.Length; index++)
            {
                var exists = index < towerRoster.Length;
                rows[index].gameObject.SetActive(exists);
                if (!exists) continue;
                var unit = towerRoster[index];
                var picked = roster.FindAvailable(tower, unit.Type, PreferredId(tower, unit.Type)) == unit;
                rows[index].interactable = unit.Status == PatrolUnitStatus.Available;
                captions[index].SetLocalized($"{Caption(unit)}    {Status(unit, assignmentSector)}" + (picked ? "   ✓" : ""));
            }
        }

        private void Pick(int row)
        {
            if (row >= towerRoster.Length) return;
            var unit = towerRoster[row];
            if (unit.Status != PatrolUnitStatus.Available) return;
            preferred[(unit.Owner, unit.Type)] = unit.Id;
            refresh?.Invoke();
        }

        internal static string Caption(PatrolUnit unit) => $"{Role(unit.Type)} {unit.Id.Substring(unit.Id.LastIndexOf('-') + 1)}";

        internal static string Role(PatrolUnitType type) => type switch
        {
            PatrolUnitType.FireCrew           => "⟦operationsConsole.firefighters⟧",
            PatrolUnitType.Maintenance        => "⟦operationsConsole.technicians⟧",
            PatrolUnitType.SearchAndRescue    => "⟦operationsConsole.rescuers⟧",
            PatrolUnitType.WildlifeSpecialist => "⟦operationsConsole.biologists⟧",
            PatrolUnitType.Hunter             => "⟦operationsConsole.hunters⟧",
            _                                => "⟦operationsConsole.rangers⟧"
        };

        private static string Status(PatrolUnit unit, Func<string, string> assignmentSector)
        {
            if (unit.Status == PatrolUnitStatus.Available) return "⟦patrolTeamPicker.ready⟧";
            if (unit.Status == PatrolUnitStatus.Unavailable) return "⟦patrolTeamPicker.unavailable⟧";
            var sector = assignmentSector(unit.AssignmentId);
            return unit.HasArrived ? $"⟦patrolTeamPicker.on_site¦{sector}⟧" : $"⟦patrolTeamPicker.eta_s¦{Math.Ceiling(unit.TravelRemaining.TotalSeconds)}¦{sector}⟧";
        }
    }
}
