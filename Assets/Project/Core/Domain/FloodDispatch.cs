namespace TheLastWatch.Core.Domain
{
    // Both directions of each decision have their own dispatch note. Left is the risk left
    // unattended if the player chooses the right-hand measure, and vice versa.
    internal static class FloodDispatch
    {
        internal readonly struct Note
        {
            internal readonly IncidentPriority Priority;
            internal readonly string Text;
            internal Note(IncidentPriority priority, string text)
            {
                Priority = priority;
                Text = text;
            }
        }

        private static Note Low(string text) => new(IncidentPriority.Low, text);
        private static Note Normal(string text) => new(IncidentPriority.Normal, text);
        private static Note High(string text) => new(IncidentPriority.High, text);
        private static Note Critical(string text) => new(IncidentPriority.Critical, text);

        private static readonly (Note Left, Note Right)[] Calls = {
            (High("⟦floodDispatch.fresh_tracks_by_tent_owner⟧"), Normal("⟦floodDispatch.intermittent_signal_from_post⟧")),
            (High("⟦floodDispatch.deer_limping_by_boardwalk⟧"), Normal("⟦floodDispatch.loose_railing_at_entrance⟧")),
            (Normal("⟦floodDispatch.two_fell_behind_in_radio⟧"), High("⟦floodDispatch.group_heading_for_nests⟧")),

            (Normal("⟦floodDispatch.one_passenger_left_by_cabins⟧"), High("⟦floodDispatch.barrier_blocking_bus⟧")),
            (Critical("⟦floodDispatch.moose_panicking_near_bus⟧"), Normal("⟦floodDispatch.ground_washed_out_under_fence⟧")),
            (Critical("⟦floodDispatch.sparks_falling_on_crates⟧"), Normal("⟦floodDispatch.two_entered_nursery⟧")),

            (High("⟦floodDispatch.light_out_no_contact_with⟧"), Critical("⟦floodDispatch.boards_breaking_underfoot⟧")),
            (Normal("⟦floodDispatch.sandbar_entrance_rope_removed⟧"), High("⟦floodDispatch.fawn_trapped_in_reeds⟧")),
            (Critical("⟦floodDispatch.wave_sweeping_over_crowded_pier⟧"), High("⟦floodDispatch.water_rising_pump_offline⟧")),

            (High("⟦floodDispatch.animals_cornered⟧"), Normal("⟦floodDispatch.garden_gate_warped⟧")),
            (Low("⟦floodDispatch.old_campsite_on_islet⟧"), High("⟦floodDispatch.photographer_missed_check_in⟧")),
            (High("⟦floodDispatch.people_surrounding_herd⟧"), Normal("⟦floodDispatch.two_of_five_lights_out⟧")),

            (High("⟦floodDispatch.dead_tree_smoking_by_depot⟧"), Normal("⟦floodDispatch.backup_failed_test⟧")),
            (Critical("⟦floodDispatch.smoke_trapping_schoolchildren⟧"), High("⟦floodDispatch.deer_battering_gate⟧")),
            (High("⟦floodDispatch.peat_smouldering_in_two_places⟧"), Normal("⟦floodDispatch.fence_section_down⟧")),

            (High("⟦floodDispatch.technicians_overdue_after_dark⟧"), Normal("⟦floodDispatch.post_on_backup_frequency⟧")),
            (High("⟦floodDispatch.illegal_trapping_in_bay⟧"), Critical("⟦floodDispatch.person_fell_from_pier⟧")),
            (Normal("⟦floodDispatch.station_battery_below_half⟧"), Low("⟦floodDispatch.old_tracks_near_nests⟧")),

            (High("⟦floodDispatch.cars_entering_oncoming_lane⟧"), High("⟦floodDispatch.badger_unable_to_stand⟧")),
            (High("⟦floodDispatch.child_missing_at_boarding⟧"), Critical("⟦floodDispatch.kitchen_curtain_on_fire⟧")),
            (Normal("⟦floodDispatch.gate_sagging⟧"), Normal("⟦floodDispatch.drivers_off_trail⟧")),

            (Normal("⟦floodDispatch.guards_delayed_still_in_contact⟧"), High("⟦floodDispatch.one_battery_left_at_base⟧")),
            (Critical("⟦floodDispatch.people_being_swept_off_islet⟧"), High("⟦floodDispatch.fawn_stuck_in_shallows⟧")),
            (High("⟦floodDispatch.current_pushed_gate_open⟧"), Normal("⟦floodDispatch.beaver_lodge_damaged⟧")),

            (Critical("⟦floodDispatch.flood_at_observer_s_rooftop⟧"), High("⟦floodDispatch.readings_lost_at_flood_peak⟧")),
            (Critical("⟦floodDispatch.deer_going_under⟧"), Normal("⟦floodDispatch.fish_pen_seam_split⟧")),
            (High("⟦floodDispatch.burning_smell_by_transformer⟧"), Normal("⟦floodDispatch.convoy_awaiting_guide⟧")),

            (Low("⟦floodDispatch.old_boots_by_basement⟧"), Normal("⟦floodDispatch.water_intake_pressure_dropping⟧")),
            (High("⟦floodDispatch.fish_stranded_in_backwater⟧"), Critical("⟦floodDispatch.cliff_crumbling_under_visitors⟧")),
            (Low("⟦floodDispatch.old_camp_beyond_fence⟧"), Normal("⟦floodDispatch.two_roadside_sections_missing⟧")),

            (Normal("⟦floodDispatch.owners_lost_still_in_contact⟧"), High("⟦floodDispatch.burning_smell_in_panel⟧")),
            (High("⟦floodDispatch.doe_seeking_way_to_fawn⟧"), Normal("⟦floodDispatch.loose_mesh_by_trail⟧")),
            (Normal("⟦floodDispatch.volunteers_crossed_boundary⟧"), High("⟦floodDispatch.boat_running_aground_without_beacon⟧")),

            (Normal("⟦floodDispatch.inspector_lost_detour_in_contact⟧"), High("⟦floodDispatch.bridge_beam_sagging⟧")),
            (Low("⟦floodDispatch.yesterday_s_tracks_in_marsh⟧"), Normal("⟦floodDispatch.boards_shifted_at_bend⟧")),
            (Normal("⟦floodDispatch.group_waiting_at_fork⟧"), Low("⟦floodDispatch.cold_fire_pit_by_nest⟧"))
        };

        internal static Note For(int chapter, int choice) =>
            choice == 1 ? Calls[chapter].Right : Calls[chapter].Left;
    }
}
