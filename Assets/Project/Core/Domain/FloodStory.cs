using System;

namespace TheLastWatch.Core.Domain
{
    // The two measures compete for the same field crew. The uncovered risk becomes a call.
    public sealed class FloodChapter
    {
        public readonly int Sector;
        public readonly string Message, Left, Right;
        public readonly IncidentType LeftRisk, RightRisk;

        public FloodChapter(int sector, string message, string left, IncidentType leftRisk,
            string right, IncidentType rightRisk)
        {
            Sector = sector;
            Message = message;
            Left = left;
            Right = right;
            LeftRisk = leftRisk;
            RightRisk = rightRisk;
        }
    }

    public static class FloodStory
    {
        private const IncidentType Search = IncidentType.LostTourist, Animal = IncidentType.InjuredAnimal,
            Repair = IncidentType.EquipmentFailure, Fence = IncidentType.FenceBreach,
            Entry = IncidentType.Trespass, Fire = IncidentType.Fire, Illegal = IncidentType.Poaching;

        public static readonly string[] Titles = {
            "⟦floodStory.the_water_mark⟧", "⟦floodStory.the_last_bus⟧", "⟦floodStory.opposite_banks⟧", "⟦floodStory.animal_trail⟧",
            "⟦floodStory.dry_lightning⟧", "⟦floodStory.radio_silence⟧", "⟦floodStory.detour⟧", "⟦floodStory.island⟧", "⟦floodStory.the_crest⟧",
            "⟦floodStory.silt_on_the_steps⟧", "⟦floodStory.homecoming⟧", "⟦floodStory.open_valley⟧"
        };

        public static readonly FloodChapter[] Chapters = {
            new(8,"⟦floodStory.lena_hydrologist_water_rose_two⟧","⟦floodStory.find_the_camper⟧",Search,"⟦floodStory.raise_the_cable⟧",Repair),
            new(0,"⟦floodStory.marat_ranger_deer_are_on⟧","⟦floodStory.clear_a_path_for_the⟧",Animal,"⟦floodStory.secure_the_railing⟧",Fence),
            new(3,"⟦floodStory.administrator_guests_are_arguing_over⟧","⟦floodStory.gather_stragglers⟧",Search,"⟦floodStory.close_the_nesting_trail⟧",Entry),

            new(3,"⟦floodStory.driver_twenty_three_names_on⟧","⟦floodStory.check_list_at_cabins⟧",Search,"⟦floodStory.clear_the_exit⟧",Repair),
            new(4,"⟦floodStory.marat_the_bus_needs_the⟧","⟦floodStory.lead_moose_away⟧",Animal,"⟦floodStory.repair_the_fence⟧",Fence),
            new(5,"⟦floodStory.lena_the_driver_went_back⟧","⟦floodStory.cut_shed_power⟧",Fire,"⟦floodStory.close_the_nursery⟧",Entry),

            new(2,"⟦floodStory.road_crew_two_boards_washed⟧","⟦floodStory.check_far_bank⟧",Search,"⟦floodStory.secure_the_boards⟧",Repair),
            new(8,"⟦floodStory.marat_walkers_are_bypassing_debris⟧","⟦floodStory.cordon_off_sandbar⟧",Fence,"⟦floodStory.guide_animals_out⟧",Animal),
            new(7,"⟦floodStory.lena_bridge_closed_for_inspection⟧","⟦floodStory.evacuate_pier⟧",Search,"⟦floodStory.deliver_pump⟧",Repair),

            new(1,"⟦floodStory.asya_biologist_the_herd_reached⟧","⟦floodStory.guide_the_herd⟧",Animal,"⟦floodStory.keep_fence_intact⟧",Fence),
            new(0,"⟦floodStory.marat_fresh_human_tracks_by⟧","⟦floodStory.check_the_islet⟧",Illegal,"⟦floodStory.find_photographer⟧",Search),
            new(2,"⟦floodStory.asya_cars_are_piling_up⟧","⟦floodStory.move_visitors_back⟧",Entry,"⟦floodStory.restore_lighting⟧",Repair),

            new(6,"⟦floodStory.duty_officer_lightning_struck_a⟧","⟦floodStory.check_dead_tree⟧",Fire,"⟦floodStory.start_backup⟧",Repair),
            new(1,"⟦floodStory.asya_smoke_settled_in_the⟧","⟦floodStory.evacuate_group⟧",Search,"⟦floodStory.open_pen⟧",Animal),
            new(4,"⟦floodStory.marat_no_rain_by_the⟧","⟦floodStory.soak_the_peat⟧",Fire,"⟦floodStory.raise_fence⟧",Fence),

            new(5,"⟦floodStory.technician_repeater_offline_two_technicians⟧","⟦floodStory.send_search_party⟧",Search,"⟦floodStory.set_up_spare_antenna⟧",Repair),
            new(7,"⟦floodStory.asya_with_the_link_down⟧","⟦floodStory.check_restricted_bay⟧",Illegal,"⟦floodStory.check_pier⟧",Search),
            new(6,"⟦floodStory.technician_antenna_on_battery_permanent⟧","⟦floodStory.run_a_cable⟧",Repair,"⟦floodStory.guard_nesting_area⟧",Entry),

            new(4,"⟦floodStory.road_crew_trucks_took_the⟧","⟦floodStory.restore_signs⟧",Repair,"⟦floodStory.divert_traffic⟧",Animal),
            new(3,"⟦floodStory.administrator_camp_is_now_a⟧","⟦floodStory.search_camp⟧",Search,"⟦floodStory.check_kitchen⟧",Fire),
            new(2,"⟦floodStory.marat_drivers_cut_a_shortcut⟧","⟦floodStory.reinforce_gate⟧",Fence,"⟦floodStory.block_shortcut⟧",Entry),

            new(5,"⟦floodStory.lena_base_is_only_accessible⟧","⟦floodStory.relieve_guards⟧",Search,"⟦floodStory.deliver_batteries⟧",Repair),
            new(0,"⟦floodStory.asya_one_dry_spot_left⟧","⟦floodStory.pick_up_hikers⟧",Search,"⟦floodStory.move_herd⟧",Animal),
            new(1,"⟦floodStory.marat_logs_are_floating_toward⟧","⟦floodStory.protect_gate⟧",Fence,"⟦floodStory.divert_log⟧",Animal),

            new(8,"⟦floodStory.lena_water_at_the_top⟧","⟦floodStory.rescue_observer⟧",Search,"⟦floodStory.recover_recorder⟧",Repair),
            new(7,"⟦floodStory.asya_the_surge_reached_the⟧","⟦floodStory.rescue_deer⟧",Animal,"⟦floodStory.secure_pens⟧",Fence),
            new(6,"⟦floodStory.duty_officer_substation_flooding_in⟧","⟦floodStory.cut_power⟧",Fire,"⟦floodStory.meet_convoy⟧",Search),

            new(5,"⟦floodStory.lena_down_a_centimetre_in⟧","⟦floodStory.check_basement⟧",Search,"⟦floodStory.clear_water_intake⟧",Repair),
            new(8,"⟦floodStory.asya_the_channel_dried_up⟧","⟦floodStory.return_fish_to_river⟧",Animal,"⟦floodStory.move_people_back⟧",Search),
            new(4,"⟦floodStory.marat_people_are_collecting_debris⟧","⟦floodStory.check_tracks⟧",Illegal,"⟦floodStory.restore_boundary⟧",Fence),

            new(3,"⟦floodStory.administrator_cabin_owners_want_to⟧","⟦floodStory.escort_owners⟧",Search,"⟦floodStory.check_panels⟧",Fire),
            new(1,"⟦floodStory.asya_the_herd_is_returning⟧","⟦floodStory.leave_a_passage⟧",Animal,"⟦floodStory.finish_fence⟧",Fence),
            new(7,"⟦floodStory.marat_volunteers_await_a_guide⟧","⟦floodStory.guide_volunteers⟧",Entry,"⟦floodStory.fix_beacon⟧",Repair),

            new(2,"⟦floodStory.board_today_we_decide_the⟧","⟦floodStory.check_detour⟧",Search,"⟦floodStory.test_deck⟧",Repair),
            new(0,"⟦floodStory.asya_i_saw_young_animals⟧","⟦floodStory.protect_the_young⟧",Animal,"⟦floodStory.move_walkway⟧",Repair),
            new(8,"⟦floodStory.lena_water_back_at_the⟧","⟦floodStory.escort_group⟧",Search,"⟦floodStory.check_shore_nests⟧",Entry)
        };
    }
}
