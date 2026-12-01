// OWNER: TEAM FILE (shared skeleton - everyone)
// =====================================================================
// MIDDLE LAYER - clsLists   (TEAM FILE - shared skeleton)
// Lists of allowed values agreed by the whole team in Sprint 1.
// They match the CHECK constraints in the SQL tables, so every member
// uses the same spelling ("Football", not "football").
// =====================================================================

namespace SquadUp.Web.Models
{
    public static class clsLists
    {
        // Used by Players.PreferredSport (Admin) and Games.Sport (Management)
        public static readonly string[] Sports = { "Football", "Basketball", "Badminton", "Other" };

        // Used by Games.SkillLevel (Management)
        public static readonly string[] SkillLevels = { "Beginner", "Mixed", "Advanced" };

        // Used by Registrations.Status (Registration)
        public static readonly string[] RegistrationStatuses = { "Confirmed", "Cancelled", "Attended", "NoShow" };

        // Used by Games.Status (Management)
        public static readonly string[] GameStatuses = { "Draft", "Open", "Cancelled", "Completed" };
    }
}
