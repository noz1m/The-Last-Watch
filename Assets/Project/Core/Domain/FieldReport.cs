namespace TheLastWatch.Core.Domain
{
    public static class FieldReport
    {
        // Four grades, from a precautionary check to immediate danger.
        private static readonly string[,] Reports = {
            {"⟦fieldReport.late_for_check_in⟧", "⟦fieldReport.off_trail_still_in_contact⟧", "⟦fieldReport.nightfall_lost_contact⟧", "⟦fieldReport.water_cut_off_the_exit⟧"},
            {"⟦fieldReport.cold_ashes⟧", "⟦fieldReport.distant_smoke_source_unknown⟧", "⟦fieldReport.dry_grass_smouldering⟧", "⟦fieldReport.fire_spreading_to_homes⟧"},
            {"⟦fieldReport.bent_post⟧", "⟦fieldReport.joint_coming_apart⟧", "⟦fieldReport.road_access_exposed⟧", "⟦fieldReport.herd_running_onto_highway⟧"},
            {"⟦fieldReport.old_limp⟧", "⟦fieldReport.animal_favouring_one_paw⟧", "⟦fieldReport.unable_to_stand⟧", "⟦fieldReport.animal_drowning⟧"},
            {"⟦fieldReport.recording_fault⟧", "⟦fieldReport.on_backup_power⟧", "⟦fieldReport.lost_contact_with_post⟧", "⟦fieldReport.pump_failure_near_homes⟧"},
            {"⟦fieldReport.tracks_near_old_trail⟧", "⟦fieldReport.person_beyond_sign⟧", "⟦fieldReport.group_in_rockfall_zone⟧", "⟦fieldReport.people_on_crumbling_edge⟧"},
            {"⟦fieldReport.old_campsite⟧", "⟦fieldReport.fresh_tracks_in_sanctuary⟧", "⟦fieldReport.illegal_trapping⟧", "⟦fieldReport.animal_choking_in_net⟧"}
        };

        public static IncidentPriority Grade(Incident call)
        {
            // Stable across save/restore and both peers, independent of the chosen priority.
            int value = (int)call.Type;
            foreach (var c in call.Id) value = (value * 31 + c) % 997;
            return (IncidentPriority)(1 + value % 4);
        }

        public static string Detail(Incident call) => Reports[(int)call.Type, (int)Grade(call)-1];
    }
}
