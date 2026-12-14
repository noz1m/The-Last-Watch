using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public class FloodCampaignTests
    {
        [TestCase(1,0)]
        [TestCase(2,7)]
        public void FullRoute(int side, int delayed)
        {
            var game = new FloodCampaign();
            var ids = new HashSet<string>();
            Assert.AreEqual(FloodCampaign.Chapters,FloodStory.Chapters.Length);
            for (int i = 0; i < FloodCampaign.Chapters; i++)
            {
                Assert.IsTrue(game.Valid && game.Briefing);
                Assert.IsFalse(game.Due);
                Assert.Throws<InvalidOperationException>(() => game.Debrief(0));
                game.Choose(side);
                Assert.Throws<InvalidOperationException>(() => game.Choose(side));
                Assert.AreEqual(side == 1 ? game.Story.RightRisk : game.Story.LeftRisk, game.CallType);
                for (int j = 0; j < 7; j++)
                {
                    game.elapsed = game.next;
                    Assert.IsTrue(ids.Add(game.CallId));
                    Assert.IsNotNull(ReserveSectors.All[game.SectorIndex]);
                    PatrolSpecialization.RequiredFor(game.CallType);
                    game.RecordCall();
                    Assert.IsFalse(game.Due);
                }
                if (game.Part == 3) Assert.AreEqual(660,game.elapsed);
                game.Debrief(delayed);
            }
            Assert.AreEqual(252,ids.Count);
            Assert.IsTrue(game.Valid && game.Finished && !game.Due);
            Assert.Throws<InvalidOperationException>(() => game.Choose(1));
            Assert.AreEqual(delayed * 36,game.late);
        }

        [Test]
        public void PriorityJudgementAffectsRecovery()
        {
            var accurate = new FloodCampaign();
            var rushed = new FloodCampaign();
            foreach (var state in new[]{accurate,rushed})
            {
                state.Choose(1);
                for (int i=0;i<7;i++)
                {
                    state.elapsed = state.next;
                    var incident = new Incident(state.CallId,ReserveSectors.All[state.SectorIndex].Id,state.CallType);
                    Assert.IsNotEmpty(FieldReport.Detail(incident));
                    state.RecordCall();
                }
            }
            accurate.Debrief(0,7);
            rushed.Debrief(0,2);
            Assert.AreEqual(3,accurate.access-rushed.access);
        }

        [TestCase(1,true)]
        [TestCase(1,false)]
        [TestCase(2,true)]
        [TestCase(2,false)]
        public void MorningReportSurvivesTwoOtherChapters(int side, bool stable)
        {
            var game = new FloodCampaign();
            for (int chapter=0; chapter<FloodCampaign.Chapters; chapter++)
            {
                var morning = game.Part == 1;
                game.Choose(morning ? side : 3-side);
                PatrolUnitType? previous = null;
                for (int j=0; j<7; j++)
                {
                    game.elapsed = game.next;
                    var profile = PatrolSpecialization.RequiredFor(game.CallType);
                    Assert.AreNotEqual(previous, profile);
                    previous = profile;
                    if (morning && game.Day>1 && j==2)
                    {
                        var yesterday = FloodStory.Chapters[chapter-3];
                        Assert.AreEqual(yesterday.Sector,game.SectorIndex);
                        Assert.AreEqual(side==1 ? yesterday.RightRisk : yesterday.LeftRisk,game.CallType);
                        var call = new Incident(game.CallId,ReserveSectors.All[game.SectorIndex].Id,game.CallType);
                        Assert.IsTrue(game.IsFollowUp(call));
                        StringAssert.Contains(stable ? game.FollowUp.Stable : game.FollowUp.Urgent,game.RadioMessage);
                        Assert.AreEqual(stable ? IncidentPriority.Normal : IncidentPriority.High,game.TargetPriority(call));
                    }
                    game.RecordCall();
                }
                game.Debrief(0,7,morning ? stable : !stable);
            }
            Assert.IsNull(game.FollowUp);
        }

        [Test]
        public void EveryOpeningHasItsOwnFieldNoteAndLegacySavesKeepTheirGrades()
        {
            var notes = new HashSet<string>();
            for (int i=0;i<FloodCampaign.Chapters;i++)
            for (int side=1;side<=2;side++)
            {
                var game = new FloodCampaign {chapter=i};
                game.Choose(side);
                var incident = new Incident(game.CallId,ReserveSectors.All[game.SectorIndex].Id,game.CallType);
                Assert.IsTrue(notes.Add(game.Detail(incident)),game.Detail(incident));
                Assert.IsTrue(Enum.IsDefined(typeof(IncidentPriority),game.TargetPriority(incident)));
                game.contextualReports = false;
                Assert.AreEqual(FieldReport.Detail(incident),game.Detail(incident));
                Assert.AreEqual(FieldReport.Grade(incident),game.TargetPriority(incident));
            }
            Assert.AreEqual(72,notes.Count);
        }

        [Test]
        public void FiveOutcomes()
        {
            var game = new FloodCampaign();
            var variants = new HashSet<string>{game.Ending};
            game.people = game.nature = game.access = 75;
            variants.Add(game.Ending);
            game.nature = 39;
            variants.Add(game.Ending);
            game.access = 39;
            variants.Add(game.Ending);
            game.people = 39;
            variants.Add(game.Ending);
            Assert.AreEqual(5,variants.Count);
        }
    }
}
