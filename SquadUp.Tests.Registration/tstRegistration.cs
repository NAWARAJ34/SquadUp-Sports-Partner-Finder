// OWNER: REGISTRATION component - Game Registrations
// =====================================================================
// TESTS - REGISTRATION component: clsRegistration (Valid boundaries + join, leave, overlap, attendance rules)
// =====================================================================

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SquadUp.Web.Models;

namespace SquadUp.Tests
{
    [TestClass]
    public class tstRegistration
    {
        // An open game tomorrow (times in UTC, like the database) with 2 of 10 places taken, organised by player 1
        private static clsGame OpenGame()
        {
            DateTime start = DateTime.UtcNow.Date.AddDays(1).AddHours(18);
            return new clsGame
            {
                GameID = 1, OrganiserID = 1, Status = "Open",
                StartAt = start, EndAt = start.AddHours(1),
                Capacity = 10, Occupancy = 2
            };
        }

        [TestMethod] public void InstanceOK() { Assert.IsNotNull(new clsRegistration()); }

        // ---------- Valid(gameId, playerId, status) - boundary tests for the test log ----------
        private static string Check(string gameId = "5", string playerId = "3", string status = "Confirmed")
        {
            return new clsRegistration().Valid(gameId, playerId, status);
        }

        [TestMethod] public void ValidMethodOK() { Assert.AreEqual("", Check()); }

        // GameID: whole number 1 .. 2147483647
        [TestMethod] public void GameIdExtremeMin() { Assert.AreNotEqual("", Check(gameId: "-2147483648")); }
        [TestMethod] public void GameIdMinLessOne() { Assert.AreNotEqual("", Check(gameId: "0")); }
        [TestMethod] public void GameIdMin() { Assert.AreEqual("", Check(gameId: "1")); }
        [TestMethod] public void GameIdMinPlusOne() { Assert.AreEqual("", Check(gameId: "2")); }
        [TestMethod] public void GameIdMaxLessOne() { Assert.AreEqual("", Check(gameId: "2147483646")); }
        [TestMethod] public void GameIdMax() { Assert.AreEqual("", Check(gameId: "2147483647")); }
        [TestMethod] public void GameIdMaxPlusOne() { Assert.AreNotEqual("", Check(gameId: "2147483648")); }
        [TestMethod] public void GameIdMid() { Assert.AreEqual("", Check(gameId: "1073741823")); }
        [TestMethod] public void GameIdExtremeMax() { Assert.AreNotEqual("", Check(gameId: "99999999999999")); }
        [TestMethod] public void GameIdInvalidType() { Assert.AreNotEqual("", Check(gameId: "abc")); }
        [TestMethod] public void GameIdBlank() { Assert.AreNotEqual("", Check(gameId: "")); }

        // PlayerID: whole number 1 .. 2147483647
        [TestMethod] public void PlayerIdMinLessOne() { Assert.AreNotEqual("", Check(playerId: "0")); }
        [TestMethod] public void PlayerIdMin() { Assert.AreEqual("", Check(playerId: "1")); }
        [TestMethod] public void PlayerIdMax() { Assert.AreEqual("", Check(playerId: "2147483647")); }
        [TestMethod] public void PlayerIdMaxPlusOne() { Assert.AreNotEqual("", Check(playerId: "2147483648")); }
        [TestMethod] public void PlayerIdInvalidType() { Assert.AreNotEqual("", Check(playerId: "1.5")); }

        // Status: one of the four allowed values
        [TestMethod] public void StatusEveryValidValue()
        {
            foreach (string status in clsRegistration.Statuses) { Assert.AreEqual("", Check(status: status)); }
        }
        [TestMethod] public void StatusBlank() { Assert.AreNotEqual("", Check(status: "")); }
        [TestMethod] public void StatusWrongCase() { Assert.AreNotEqual("", Check(status: "confirmed")); }
        [TestMethod] public void StatusInvalid() { Assert.AreNotEqual("", Check(status: "Waiting")); }

        // ---------- Join ----------
        [TestMethod] public void JoinInactivePlayerRejected() { Assert.AreNotEqual("", clsRegistration.ValidJoin(OpenGame(), false, "", false)); }
        [TestMethod] public void JoinOK() { Assert.AreEqual("", clsRegistration.ValidJoin(OpenGame(), true, "", false)); }
        [TestMethod] public void RejoinAfterLeavingOK() { Assert.AreEqual("", clsRegistration.ValidJoin(OpenGame(), true, "Cancelled", false)); }
        [TestMethod] public void JoinTwiceRejected() { Assert.AreNotEqual("", clsRegistration.ValidJoin(OpenGame(), true, "Confirmed", false)); }
        [TestMethod] public void JoinMissingGameRejected() { Assert.AreNotEqual("", clsRegistration.ValidJoin(new clsGame(), true, "", false)); }
        [TestMethod] public void JoinOverlapRejected() { Assert.AreNotEqual("", clsRegistration.ValidJoin(OpenGame(), true, "", true)); }

        [TestMethod] public void JoinLastPlaceOK()
        {
            clsGame game = OpenGame(); game.Occupancy = 9;     // 1 place left
            Assert.AreEqual("", clsRegistration.ValidJoin(game, true, "", false));
        }
        [TestMethod] public void JoinFullRejected()
        {
            clsGame game = OpenGame(); game.Occupancy = 10;    // 0 places left
            Assert.AreNotEqual("", clsRegistration.ValidJoin(game, true, "", false));
        }
        [TestMethod] public void JoinDraftRejected()
        {
            clsGame game = OpenGame(); game.Status = "Draft";
            Assert.AreNotEqual("", clsRegistration.ValidJoin(game, true, "", false));
        }
        [TestMethod] public void JoinCancelledGameRejected()
        {
            clsGame game = OpenGame(); game.Status = "Cancelled";
            Assert.AreNotEqual("", clsRegistration.ValidJoin(game, true, "", false));
        }
        [TestMethod] public void JoinStartedGameRejected()
        {
            clsGame game = OpenGame(); game.StartAt = DateTime.UtcNow.AddMinutes(-5); game.EndAt = DateTime.UtcNow.AddHours(1);
            Assert.AreNotEqual("", clsRegistration.ValidJoin(game, true, "", false));
        }

        // ---------- Leave ----------
        [TestMethod] public void LeaveOK() { Assert.AreEqual("", clsRegistration.ValidLeave(OpenGame(), 2, "Confirmed")); }
        [TestMethod] public void OrganiserCannotLeave() { Assert.AreNotEqual("", clsRegistration.ValidLeave(OpenGame(), 1, "Confirmed")); }
        [TestMethod] public void LeaveWithoutPlaceRejected() { Assert.AreNotEqual("", clsRegistration.ValidLeave(OpenGame(), 2, "")); }
        [TestMethod] public void LeaveAlreadyLeftRejected() { Assert.AreNotEqual("", clsRegistration.ValidLeave(OpenGame(), 2, "Cancelled")); }

        // ---------- Overlap boundaries (10:00-11:00 vs other slots) ----------
        private static readonly DateTime Ten = DateTime.Today.AddHours(10);
        [TestMethod] public void OverlapSameTime() { Assert.IsTrue(clsRegistration.Overlaps(Ten, Ten.AddHours(1), Ten, Ten.AddHours(1))); }
        [TestMethod] public void OverlapPartly() { Assert.IsTrue(clsRegistration.Overlaps(Ten, Ten.AddHours(1), Ten.AddMinutes(30), Ten.AddHours(2))); }
        [TestMethod] public void OverlapOneMinute() { Assert.IsTrue(clsRegistration.Overlaps(Ten, Ten.AddHours(1), Ten.AddMinutes(59), Ten.AddHours(2))); }
        [TestMethod] public void BackToBackAllowed() { Assert.IsFalse(clsRegistration.Overlaps(Ten, Ten.AddHours(1), Ten.AddHours(1), Ten.AddHours(2))); }
        [TestMethod] public void BackToBackBeforeAllowed() { Assert.IsFalse(clsRegistration.Overlaps(Ten, Ten.AddHours(1), Ten.AddHours(-1), Ten)); }
        [TestMethod] public void SeparateGamesAllowed() { Assert.IsFalse(clsRegistration.Overlaps(Ten, Ten.AddHours(1), Ten.AddHours(3), Ten.AddHours(4))); }

        // ---------- Attendance ----------
        [TestMethod] public void AttendanceAttended() { Assert.AreEqual("", clsRegistration.ValidAttendance("Attended")); }
        [TestMethod] public void AttendanceNoShow() { Assert.AreEqual("", clsRegistration.ValidAttendance("NoShow")); }
        [TestMethod] public void AttendanceReset() { Assert.AreEqual("", clsRegistration.ValidAttendance("Confirmed")); }
        [TestMethod] public void AttendanceCancelledRejected() { Assert.AreNotEqual("", clsRegistration.ValidAttendance("Cancelled")); }
        [TestMethod] public void AttendanceBlankRejected() { Assert.AreNotEqual("", clsRegistration.ValidAttendance("")); }
        [TestMethod] public void AttendanceInvalidRejected() { Assert.AreNotEqual("", clsRegistration.ValidAttendance("Maybe")); }

        // ---------- Who may record attendance (spec: unauthorised attendance updates) ----------
        private static clsGame EndedGame(string status = "Open")
        {
            DateTime start = DateTime.UtcNow.AddHours(-3);
            return new clsGame { GameID = 4, OrganiserID = 1, Status = status, StartAt = start, EndAt = start.AddHours(1), Capacity = 10, Occupancy = 3 };
        }
        [TestMethod] public void OrganiserRecordsAttendanceOK() { Assert.AreEqual("", clsRegistration.ValidRecordAttendance(EndedGame(), 1, "Confirmed", "Attended")); }
        [TestMethod] public void OrganiserCorrectsAttendanceOK() { Assert.AreEqual("", clsRegistration.ValidRecordAttendance(EndedGame("Completed"), 1, "Attended", "NoShow")); }
        [TestMethod] public void NonOrganiserAttendanceRejected() { Assert.AreNotEqual("", clsRegistration.ValidRecordAttendance(EndedGame(), 2, "Confirmed", "Attended")); }
        [TestMethod] public void AttendanceBeforeEndRejected() { Assert.AreNotEqual("", clsRegistration.ValidRecordAttendance(OpenGame(), 1, "Confirmed", "Attended")); }
        [TestMethod] public void AttendanceCancelledGameRejected() { Assert.AreNotEqual("", clsRegistration.ValidRecordAttendance(EndedGame("Cancelled"), 1, "Confirmed", "Attended")); }
        [TestMethod] public void AttendanceForPlayerWhoLeftRejected() { Assert.AreNotEqual("", clsRegistration.ValidRecordAttendance(EndedGame(), 1, "Cancelled", "Attended")); }
        [TestMethod] public void AttendanceForNonParticipantRejected() { Assert.AreNotEqual("", clsRegistration.ValidRecordAttendance(EndedGame(), 1, "", "Attended")); }
        [TestMethod] public void AttendanceInvalidStatusRejected() { Assert.AreNotEqual("", clsRegistration.ValidRecordAttendance(EndedGame(), 1, "Confirmed", "Cancelled")); }

        // ---------- Display time ----------
        [TestMethod] public void UpcomingConfirmedPlace()
        {
            clsRegistration r = new clsRegistration { Status = "Confirmed", GameStatus = "Open", StartAt = DateTime.UtcNow.AddDays(1) };
            Assert.IsTrue(r.IsUpcoming);
        }
        [TestMethod] public void CancelledPlaceIsHistory()
        {
            clsRegistration r = new clsRegistration { Status = "Cancelled", GameStatus = "Open", StartAt = DateTime.UtcNow.AddDays(1) };
            Assert.IsFalse(r.IsUpcoming);
        }
    }
}
