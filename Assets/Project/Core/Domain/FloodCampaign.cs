using System;

namespace TheLastWatch.Core.Domain
{
    [Serializable]
    public sealed class FloodCampaign
    {
        public const int ChaptersPerDay = 3, CallsPerChapter = 7, CallsPerDay = 21;
        public const int Days = 12, Chapters = Days * ChaptersPerDay;
        public int chapter, issued, choice, late;
        // Zero keeps checkpoints written before the follow-up system compatible.
        public int yesterdayChoice, morningChoice;
        public bool yesterdayStable, morningStable;
        public int previousProfile;
        public FloodFollowUp FollowUp => !Finished && Day > 1 && Part == 1 && yesterdayChoice != 0
            ? FloodFollowUp.From(Day - 1, yesterdayChoice) : null;
        public bool IsFollowUp(Incident call) => FollowUp != null && call.Id == $"D{Day:00}-1-3";
        // Existing mid-chapter saves keep their original triage rules until the next choice.
        public bool contextualReports;
        private bool IsOpeningCall(Incident call) => contextualReports && !Briefing && !Finished &&
            call.Id == $"D{Day:00}-{Part}-1";
        public IncidentPriority TargetPriority(Incident call)
        {
            if (IsOpeningCall(call)) return FloodDispatch.For(chapter, choice).Priority;
            if (IsFollowUp(call)) return yesterdayStable ? IncidentPriority.Normal : IncidentPriority.High;
            return FieldReport.Grade(call);
        }

        public string Detail(Incident call)
        {
            if (IsOpeningCall(call)) return FloodDispatch.For(chapter, choice).Text;
            if (IsFollowUp(call)) return yesterdayStable ? "⟦floodCampaign.follow_up_check⟧" : "⟦floodCampaign.conditions_worsened⟧";
            return FieldReport.Detail(call);
        }
        public string RadioMessage => FollowUp == null ? "" :
            $"{FollowUp.Speaker}  /  {(yesterdayStable ? FollowUp.Stable : FollowUp.Urgent)}";
        public int people = 65, nature = 65, access = 65;
        public float elapsed, next, partStarted;
        public string lastReport = "";
        public int Day => Math.Min(Days, chapter / ChaptersPerDay + 1);
        public int Part => chapter % ChaptersPerDay + 1;
        public bool Finished => chapter == Chapters;
        public bool Briefing => choice == 0 && !Finished;
        public FloodChapter Story => FloodStory.Chapters[chapter];
        public bool Due => !Finished && !Briefing && issued < CallsPerChapter && elapsed >= next;
        public bool Valid => chapter >= 0 && chapter <= Chapters && issued >= 0 && issued <= CallsPerChapter &&
            yesterdayChoice >= 0 && yesterdayChoice <= 2 && morningChoice >= 0 && morningChoice <= 2 &&
            choice >= 0 && choice <= 2 && (choice != 0 || issued == 0) && (!Finished || choice == 0) &&
            elapsed >= 0 && elapsed < float.MaxValue && next >= 0 && next < float.MaxValue &&
            people >= 0 && people <= 100 && nature >= 0 && nature <= 100 && access >= 0 && access <= 100;

        public static int Group(IncidentType type) => type switch
        {
            IncidentType.LostTourist or IncidentType.Fire => 0,
            IncidentType.EquipmentFailure or IncidentType.FenceBreach => 2,
            _ => 1
        };
        public static string Factor(IncidentType type) => new[]{"⟦floodCampaign.people⟧","⟦floodCampaign.nature⟧","⟦floodCampaign.access⟧"}[Group(type)];
        public IncidentType Risk => choice == 1 ? Story.RightRisk : Story.LeftRisk;
        public void Choose(int side)
        {
            if (!Briefing || (side != 1 && side != 2)) throw new InvalidOperationException();
            partStarted = elapsed;
            contextualReports = true;
            choice = side;
            Adjust(Group(side == 1 ? Story.LeftRisk : Story.RightRisk), 5);
            Adjust(Group(Risk), -4);
        }

        private void Adjust(int group, int amount)
        {
            int Bound(int value) => Math.Max(0, Math.Min(100, value + amount));
            if (group == 0) people = Bound(people);
            else if (group == 1) nature = Bound(nature);
            else access = Bound(access);
        }

        public string CallId => $"D{Day:00}-{Part}-{issued + 1}";
        private bool ReturnVisit => issued == 2 && FollowUp != null;
        public int SectorIndex => ReturnVisit ? FollowUp.Sector : issued == 0 ? Story.Sector :
            (Story.Sector + issued * (chapter % 2 == 0 ? 4 : 5)) % ReserveSectors.All.Count;
        public IncidentType CallType
        {
            get
            {
                if (issued == 0) return Risk;
                if (ReturnVisit) return FollowUp.Type;
                var candidate = BackgroundCall();
                var upcoming = issued == 1 ? FollowUp : null;
                bool Fits(IncidentType type) =>
                    (int)PatrolSpecialization.RequiredFor(type) + 1 != previousProfile &&
                    (upcoming == null || PatrolSpecialization.RequiredFor(type) != PatrolSpecialization.RequiredFor(upcoming.Type));
                if (Fits(candidate)) return candidate;
                if (Fits(Story.LeftRisk)) return Story.LeftRisk;
                if (Fits(Story.RightRisk)) return Story.RightRisk;
                if (Fits(IncidentType.InjuredAnimal)) return IncidentType.InjuredAnimal;
                if (Fits(IncidentType.Trespass)) return IncidentType.Trespass;
                return IncidentType.EquipmentFailure;
            }
        }

        private IncidentType BackgroundCall()
        {
            // Trouble follows the weakest service. Other calls follow the local terrain.
            if (issued == 4) return access < Math.Min(people, nature) ? IncidentType.EquipmentFailure :
                nature < people ? IncidentType.InjuredAnimal : IncidentType.LostTourist;
            var roll = (chapter * 11 + issued * 3 + Day) % 5;
            if (roll == 0) return Story.LeftRisk;
            if (roll == 1) return Story.RightRisk;
            if (roll == 2) return (IncidentType)((chapter + issued) % 7);
            return SectorIndex switch {
                0 or 1 => IncidentType.InjuredAnimal, 3 or 8 => IncidentType.LostTourist,
                2 or 4 => IncidentType.FenceBreach, 7 => IncidentType.Trespass,
                _ => IncidentType.EquipmentFailure
            };
        }

        public void RecordCall()
        {
            if (!Due) throw new InvalidOperationException();
            previousProfile = (int)PatrolSpecialization.RequiredFor(CallType) + 1;
            issued++;
            // Pairs overlap on the air, then the teams have time to return.
            next = elapsed + (issued == 2 || issued == 5 ? 19 : issued == 3 || issued == 6 ? 47 : 33);
        }

        public void Debrief(int delayed, int accurate = CallsPerChapter, bool firstHandledWell = true)
        {
            if (Finished || issued != CallsPerChapter || delayed < 0 || delayed > issued || accurate < 0 || accurate > issued)
                throw new InvalidOperationException();
            late += delayed;
            var delta = (delayed == 0 ? 2 : -delayed) + (accurate >= 6 ? 1 : accurate <= 3 ? -2 : 0);
            Adjust(Group(Risk), delta);
            lastReport = (choice == 1 ? Story.Left : Story.Right) +
                $"⟦floodCampaign.late_accurate¦{delayed}¦{accurate}¦{Factor(Risk)}¦{delta:+0;-0;0}⟧";
            if (Part == 1)
            {
                morningChoice = choice;
                morningStable = firstHandledWell;
            }
            if (Part == ChaptersPerDay)
            {
                yesterdayChoice = morningChoice;
                yesterdayStable = morningStable;
                morningChoice = 0;
                morningStable = false;
            }
            chapter++;
            issued = choice = 0;
            partStarted = next;
            if (chapter % ChaptersPerDay == 0) elapsed = next = partStarted = 0;
        }

        public string Ending => people < 40 ? "⟦floodCampaign.the_search_continues_the_valley⟧" :
            access < 40 ? "⟦floodCampaign.the_crossing_is_unsafe_supplies⟧" :
            nature < 40 ? "⟦floodCampaign.everyone_got_out_but_the⟧" :
            Math.Min(people, Math.Min(nature, access)) >= 75 ? "⟦floodCampaign.both_trails_are_open_a⟧" :
            "⟦floodCampaign.the_board_opened_the_upper⟧";
    }
}
