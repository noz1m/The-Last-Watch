using System;

namespace TheLastWatch.Core.Domain
{
    public static class PatrolSpecialization
    {
        public static PatrolUnitType RequiredFor(IncidentType incident) => incident switch
        {
            IncidentType.Fire => PatrolUnitType.FireCrew,
            IncidentType.LostTourist => PatrolUnitType.SearchAndRescue,
            IncidentType.FenceBreach => PatrolUnitType.Maintenance,
            IncidentType.EquipmentFailure => PatrolUnitType.Maintenance,
            IncidentType.InjuredAnimal => PatrolUnitType.WildlifeSpecialist,
            IncidentType.Trespass => PatrolUnitType.Ranger,
            IncidentType.Poaching => PatrolUnitType.Hunter,
            _ => throw new ArgumentOutOfRangeException(nameof(incident))
        };
    }
}
