using System;

namespace TheLastWatch.Core.Domain
{
    // The morning assignment that received the second crew gets a field check the next day.
    public sealed class FloodFollowUp
    {
        public readonly string Speaker, Stable, Urgent;
        public readonly IncidentType Type;
        public readonly int Sector;

        private FloodFollowUp(int day, int choice, string speaker, string stable, string urgent)
        {
            var morning = FloodStory.Chapters[(day - 1) * FloodCampaign.ChaptersPerDay];
            Sector = morning.Sector;
            Type = choice == 1 ? morning.RightRisk : morning.LeftRisk;
            Speaker = speaker;
            Stable = stable;
            Urgent = urgent;
        }

        public static FloodFollowUp From(int day, int choice)
        {
            if (day < 1 || day >= FloodCampaign.Days || choice < 1 || choice > 2)
                throw new ArgumentOutOfRangeException();
            return Reports[(day - 1) * 2 + choice - 1];
        }

        private static readonly FloodFollowUp[] Reports = {
            new(1,1,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.cable_raised_before_the_flood⟧","⟦floodFollowUp.connector_flooded_we_re_losing⟧"),
            new(1,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.the_camper_got_away_check⟧","⟦floodFollowUp.tracks_washed_away_the_camper⟧"),
            new(2,1,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.branch_cleared_in_time_test⟧","⟦floodFollowUp.the_branch_bent_the_drive⟧"),
            new(2,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.found_the_second_driver_check⟧","⟦floodFollowUp.another_passenger_went_missing_after⟧"),
            new(3,1,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.boards_held_measure_sag_at⟧","⟦floodFollowUp.boards_shifted_a_group_is⟧"),
            new(3,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.a_fisherman_left_the_light⟧","⟦floodFollowUp.light_flashing_across_the_river⟧"),
            new(4,1,"⟦floodFollowUp.asya⟧","⟦floodFollowUp.the_herd_got_through_check⟧","⟦floodFollowUp.fence_down_moose_are_returning⟧"),
            new(4,2,"⟦floodFollowUp.asya⟧","⟦floodFollowUp.the_herd_bypassed_the_orchard⟧","⟦floodFollowUp.doe_trapped_between_fences_unable⟧"),
            new(5,1,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.backup_online_check_outlet_pressure⟧","⟦floodFollowUp.backup_failed_water_is_at⟧"),
            new(5,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.rain_settled_the_ash_check⟧","⟦floodFollowUp.roots_smoking_again_sparks_blowing⟧"),
            new(6,1,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.antenna_stable_take_a_test⟧","⟦floodFollowUp.temporary_mast_bent_base_is⟧"),
            new(6,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.technicians_called_in_confirm_their⟧","⟦floodFollowUp.one_technician_fell_behind_last⟧"),
            new(7,1,"⟦floodFollowUp.asya⟧","⟦floodFollowUp.convoy_diverted_check_if_the⟧","⟦floodFollowUp.injured_badger_by_burrow_won⟧"),
            new(7,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.signs_restored_check_visibility_from⟧","⟦floodFollowUp.trucks_driving_against_traffic_sign⟧"),
            new(8,1,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.batteries_dry_run_a_discharge⟧","⟦floodFollowUp.batteries_got_wet_on_the⟧"),
            new(8,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.guard_relieved_confirm_boat_arrival⟧","⟦floodFollowUp.guard_boat_overdue_current_picking⟧"),
            new(9,1,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.tape_saved_compare_it_with⟧","⟦floodFollowUp.recording_stopped_at_peak_no⟧"),
            new(9,2,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.our_colleague_reached_shore_confirm⟧","⟦floodFollowUp.observer_left_the_roof_radio⟧"),
            new(10,1,"⟦floodFollowUp.lena⟧","⟦floodFollowUp.silt_removed_take_another_water⟧","⟦floodFollowUp.silt_blocked_the_filter_base⟧"),
            new(10,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.boot_owner_got_out_alone⟧","⟦floodFollowUp.knocking_in_the_basement_stairs⟧"),
            new(11,1,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.power_off_check_panels_for⟧","⟦floodFollowUp.panel_smoking_in_cabin_next⟧"),
            new(11,2,"⟦floodFollowUp.marat⟧","⟦floodFollowUp.owners_returned_check_the_exit⟧","⟦floodFollowUp.one_family_missed_the_bus⟧")
        };
    }
}
