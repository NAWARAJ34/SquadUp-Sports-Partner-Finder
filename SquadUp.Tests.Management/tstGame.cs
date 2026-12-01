// OWNER: MANAGEMENT component - Game Management
// =====================================================================
// TESTS - MANAGEMENT component: clsGame.Valid  (boundary tests used for the test logs)
// =====================================================================

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SquadUp.Web.Models;

namespace SquadUp.Tests
{
    [TestClass]
    public class tstGame
    {
        // Good test data: a game tomorrow 18:00-19:00
        private static readonly DateTime Start = DateTime.Today.AddDays(1).AddHours(18);
        private static string Iso(DateTime d) { return d.ToString("yyyy-MM-ddTHH:mm"); }

        private static string Check(string title = "Friday five-a-side", string sport = "Football",
                                    string venue = "Sports Hall", string startAt = null, string endAt = null,
                                    string skill = "Mixed", string capacity = "10")
        {
            return new clsGame().Valid(title, sport, venue,
                                       startAt ?? Iso(Start), endAt ?? Iso(Start.AddHours(1)),
                                       skill, capacity);
        }

        [TestMethod] public void InstanceOK() { Assert.IsNotNull(new clsGame()); }
        [TestMethod] public void ValidMethodOK() { Assert.AreEqual("", Check()); }

        // ---------- Title (1-80) ----------
        [TestMethod] public void TitleMinLessOne() { Assert.AreNotEqual("", Check(title: "")); }
        [TestMethod] public void TitleMin() { Assert.AreEqual("", Check(title: "a")); }
        [TestMethod] public void TitleMinPlusOne() { Assert.AreEqual("", Check(title: "aa")); }
        [TestMethod] public void TitleMaxLessOne() { Assert.AreEqual("", Check(title: new string('a', 79))); }
        [TestMethod] public void TitleMax() { Assert.AreEqual("", Check(title: new string('a', 80))); }
        [TestMethod] public void TitleMaxPlusOne() { Assert.AreNotEqual("", Check(title: new string('a', 81))); }
        [TestMethod] public void TitleMid() { Assert.AreEqual("", Check(title: new string('a', 40))); }
        [TestMethod] public void TitleExtremeMax() { Assert.AreNotEqual("", Check(title: new string('a', 1000))); }

        // ---------- Venue (1-120) ----------
        [TestMethod] public void VenueMinLessOne() { Assert.AreNotEqual("", Check(venue: "")); }
        [TestMethod] public void VenueMin() { Assert.AreEqual("", Check(venue: "a")); }
        [TestMethod] public void VenueMax() { Assert.AreEqual("", Check(venue: new string('a', 120))); }
        [TestMethod] public void VenueMaxPlusOne() { Assert.AreNotEqual("", Check(venue: new string('a', 121))); }
        [TestMethod] public void VenueMid() { Assert.AreEqual("", Check(venue: new string('a', 60))); }

        // ---------- Sport / Skill level (from list) ----------
        [TestMethod] public void SportInvalid() { Assert.AreNotEqual("", Check(sport: "Rugby")); }
        [TestMethod] public void SportBlank() { Assert.AreNotEqual("", Check(sport: "")); }
        [TestMethod] public void SkillInvalid() { Assert.AreNotEqual("", Check(skill: "Expert")); }

        // ---------- Capacity (2-30) ----------
        [TestMethod] public void CapacityExtremeMin() { Assert.AreNotEqual("", Check(capacity: "-1000")); }
        [TestMethod] public void CapacityMinLessOne() { Assert.AreNotEqual("", Check(capacity: "1")); }
        [TestMethod] public void CapacityMin() { Assert.AreEqual("", Check(capacity: "2")); }
        [TestMethod] public void CapacityMinPlusOne() { Assert.AreEqual("", Check(capacity: "3")); }
        [TestMethod] public void CapacityMaxLessOne() { Assert.AreEqual("", Check(capacity: "29")); }
        [TestMethod] public void CapacityMax() { Assert.AreEqual("", Check(capacity: "30")); }
        [TestMethod] public void CapacityMaxPlusOne() { Assert.AreNotEqual("", Check(capacity: "31")); }
        [TestMethod] public void CapacityMid() { Assert.AreEqual("", Check(capacity: "16")); }
        [TestMethod] public void CapacityExtremeMax() { Assert.AreNotEqual("", Check(capacity: "100000")); }
        [TestMethod] public void CapacityInvalidType() { Assert.AreNotEqual("", Check(capacity: "ten")); }
        [TestMethod] public void CapacityDecimal() { Assert.AreNotEqual("", Check(capacity: "10.5")); }

        // ---------- Start (future, max 1 year ahead) ----------
        [TestMethod] public void StartExtremeMin() { Assert.AreNotEqual("", Check(startAt: Iso(DateTime.Now.AddYears(-100)), endAt: Iso(DateTime.Now.AddYears(-100).AddHours(1)))); }
        [TestMethod] public void StartMinLessOne() { Assert.AreNotEqual("", Check(startAt: Iso(DateTime.Now.AddMinutes(-1)), endAt: Iso(DateTime.Now.AddHours(1)))); }
        [TestMethod] public void StartMinPlusOne() { Assert.AreEqual("", Check(startAt: Iso(DateTime.Now.AddMinutes(2)), endAt: Iso(DateTime.Now.AddHours(1)))); }
        [TestMethod] public void StartMaxLessOne() { DateTime s = DateTime.Now.AddYears(1).AddDays(-1); Assert.AreEqual("", Check(startAt: Iso(s), endAt: Iso(s.AddHours(1)))); }
        [TestMethod] public void StartMaxPlusOne() { DateTime s = DateTime.Now.AddYears(1).AddDays(1); Assert.AreNotEqual("", Check(startAt: Iso(s), endAt: Iso(s.AddHours(1)))); }
        [TestMethod] public void StartInvalidType() { Assert.AreNotEqual("", Check(startAt: "not a date")); }

        // ---------- End (after start, max 2 hours) ----------
        [TestMethod] public void EndSameAsStart() { Assert.AreNotEqual("", Check(endAt: Iso(Start))); }
        [TestMethod] public void EndBeforeStart() { Assert.AreNotEqual("", Check(endAt: Iso(Start.AddMinutes(-30)))); }
        [TestMethod] public void EndOneMinuteAfterStart() { Assert.AreEqual("", Check(endAt: Iso(Start.AddMinutes(1)))); }
        [TestMethod] public void EndMaxLessOne() { Assert.AreEqual("", Check(endAt: Iso(Start.AddHours(2).AddMinutes(-1)))); }
        [TestMethod] public void EndMax() { Assert.AreEqual("", Check(endAt: Iso(Start.AddHours(2)))); }
        [TestMethod] public void EndMaxPlusOne() { Assert.AreNotEqual("", Check(endAt: Iso(Start.AddHours(2).AddMinutes(1)))); }
        [TestMethod] public void EndExtremeMax() { Assert.AreNotEqual("", Check(endAt: Iso(Start.AddHours(12)))); }
        [TestMethod] public void EndInvalidType() { Assert.AreNotEqual("", Check(endAt: "tomorrow")); }

        // ---------- Places left ----------
        [TestMethod] public void PlacesLeftCalculated()
        {
            clsGame game = new clsGame { Capacity = 10, Occupancy = 3 };
            Assert.AreEqual(7, game.PlacesLeft);
        }
        [TestMethod] public void PlacesLeftNeverNegative()
        {
            clsGame game = new clsGame { Capacity = 2, Occupancy = 5 };
            Assert.AreEqual(0, game.PlacesLeft);
        }

        // ---------- UTC storage (spec: store UTC, display campus local time) ----------
        [TestMethod] public void StartLocalConvertsFromUtc()
        {
            DateTime utc = new DateTime(2030, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            clsGame game = new clsGame { StartAt = utc };
            Assert.AreEqual(utc.ToLocalTime(), game.StartLocal);
        }

        // ---------- Organiser permissions and status changes (spec) ----------
        // A future game organised by player 1, with 3 places taken
        private static clsGame Hosted(string status, bool ended = false)
        {
            DateTime start = ended ? DateTime.UtcNow.AddHours(-3) : DateTime.UtcNow.AddDays(1);
            return new clsGame { GameID = 9, OrganiserID = 1, Status = status, StartAt = start, EndAt = start.AddHours(1), Capacity = 10, Occupancy = status == "Draft" ? 0 : 3 };
        }

        [TestMethod] public void OrganiserAllowed() { Assert.AreEqual("", Hosted("Open").ValidOrganiser(1)); }
        [TestMethod] public void NonOrganiserRejected() { Assert.AreNotEqual("", Hosted("Open").ValidOrganiser(2)); }
        [TestMethod] public void MissingGameRejected() { Assert.AreNotEqual("", new clsGame().ValidOrganiser(1)); }

        [TestMethod] public void EditDraftOK() { Assert.AreEqual("", Hosted("Draft").ValidEdit(1, 10)); }
        [TestMethod] public void EditOpenOK() { Assert.AreEqual("", Hosted("Open").ValidEdit(1, 10)); }
        [TestMethod] public void EditByOtherPlayerRejected() { Assert.AreNotEqual("", Hosted("Open").ValidEdit(2, 10)); }
        [TestMethod] public void EditCancelledRejected() { Assert.AreNotEqual("", Hosted("Cancelled").ValidEdit(1, 10)); }
        [TestMethod] public void EditStartedRejected() { Assert.AreNotEqual("", Hosted("Open", ended: true).ValidEdit(1, 10)); }
        [TestMethod] public void CapacityEqualToOccupancyOK() { Assert.AreEqual("", Hosted("Open").ValidEdit(1, 3)); }
        [TestMethod] public void CapacityBelowOccupancyRejected() { Assert.AreNotEqual("", Hosted("Open").ValidEdit(1, 2)); }

        [TestMethod] public void PublishDraftOK() { Assert.AreEqual("", Hosted("Draft").ValidPublish(1)); }
        [TestMethod] public void PublishTwiceRejected() { Assert.AreNotEqual("", Hosted("Open").ValidPublish(1)); }
        [TestMethod] public void PublishByOtherPlayerRejected() { Assert.AreNotEqual("", Hosted("Draft").ValidPublish(2)); }
        [TestMethod] public void PublishPastDraftRejected() { Assert.AreNotEqual("", Hosted("Draft", ended: true).ValidPublish(1)); }

        [TestMethod] public void CancelDraftOK() { Assert.AreEqual("", Hosted("Draft").ValidCancel(1)); }
        [TestMethod] public void CancelFutureOpenOK() { Assert.AreEqual("", Hosted("Open").ValidCancel(1)); }
        [TestMethod] public void CancelStartedRejected() { Assert.AreNotEqual("", Hosted("Open", ended: true).ValidCancel(1)); }
        [TestMethod] public void CancelCompletedRejected() { Assert.AreNotEqual("", Hosted("Completed", ended: true).ValidCancel(1)); }

        [TestMethod] public void CompleteEndedOpenOK() { Assert.AreEqual("", Hosted("Open", ended: true).ValidComplete(1)); }
        [TestMethod] public void CompleteFutureRejected() { Assert.AreNotEqual("", Hosted("Open").ValidComplete(1)); }
        [TestMethod] public void CompleteDraftRejected() { Assert.AreNotEqual("", Hosted("Draft", ended: true).ValidComplete(1)); }

        [TestMethod] public void DeleteUnusedDraftOK() { Assert.AreEqual("", Hosted("Draft").ValidDelete(1)); }
        [TestMethod] public void DeleteOpenRejected() { Assert.AreNotEqual("", Hosted("Open").ValidDelete(1)); }
        [TestMethod] public void DeleteByOtherPlayerRejected() { Assert.AreNotEqual("", Hosted("Draft").ValidDelete(2)); }
    }
}
