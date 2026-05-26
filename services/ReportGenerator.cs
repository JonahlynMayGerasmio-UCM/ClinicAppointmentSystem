using ClinicAppointmentSystem.Models;

namespace ClinicAppointmentSystem.Services
{
    public class ReportGenerator
    {
        private readonly FileRepository _repo;
        private readonly AuditLogger _audit;

        public ReportGenerator(FileRepository repo, AuditLogger audit)
        {
            _repo  = repo;
            _audit = audit;
        }

        public void GenerateReport()
        {
            try
            {
                var all     = _repo.GetAll(includeInactive: true);
                var active  = all.Where(a => a.IsActive).ToList();
                var now     = DateTime.Now;
                var repFile = Path.Combine(_repo.DataDirectory,
                              $"report_{now:yyyyMMdd_HHmmss}.txt");

                var lines = new List<string>();
                lines.Add("==========================================================");
                lines.Add("         CLINIC APPOINTMENT SYSTEM — SUMMARY REPORT       ");
                lines.Add($"         Generated: {now:yyyy-MM-dd HH:mm:ss}            ");
                lines.Add("==========================================================");
                lines.Add(string.Empty);

                // ── Totals ──────────────────────────────────────────────────
                lines.Add("[ OVERVIEW ]");
                lines.Add($"  Total Records (all time) : {all.Count}");
                lines.Add($"  Active Records           : {active.Count}");
                lines.Add($"  Inactive (soft-deleted)  : {all.Count - active.Count}");
                lines.Add(string.Empty);

                // ── By Status ───────────────────────────────────────────────
                lines.Add("[ APPOINTMENTS BY STATUS ]");
                var byStatus = active.GroupBy(a => a.Status);
                foreach (var grp in byStatus)
                    lines.Add($"  {grp.Key,-15}: {grp.Count()}");
                lines.Add(string.Empty);

                // ── By Doctor ───────────────────────────────────────────────
                lines.Add("[ APPOINTMENTS BY DOCTOR ]");
                var byDoctor = active.GroupBy(a => a.DoctorName)
                                     .OrderByDescending(g => g.Count());
                foreach (var grp in byDoctor)
                    lines.Add($"  {grp.Key,-30}: {grp.Count()} appointment(s)");
                lines.Add(string.Empty);

                // ── Upcoming (today & future) ───────────────────────────────
                var upcoming = active
                    .Where(a => DateTime.TryParseExact(a.AppointmentDate, "yyyy-MM-dd",
                                System.Globalization.CultureInfo.InvariantCulture,
                                System.Globalization.DateTimeStyles.None, out var d)
                                && d >= now.Date
                                && a.Status == "Scheduled")
                    .OrderBy(a => a.AppointmentDate)
                    .ThenBy(a => a.AppointmentTime)
                    .ToList();

                lines.Add($"[ UPCOMING SCHEDULED APPOINTMENTS ({upcoming.Count}) ]");
                if (upcoming.Count == 0)
                {
                    lines.Add("  (none)");
                }
                else
                {
                    lines.Add($"  {"ID",-22} {"Date",-12} {"Time",-6} {"Patient",-25} {"Doctor",-25} Reason");
                    lines.Add("  " + new string('-', 110));
                    foreach (var a in upcoming)
                        lines.Add($"  {a.RecordId,-22} {a.AppointmentDate,-12} {a.AppointmentTime,-6} {a.PatientName,-25} {a.DoctorName,-25} {a.Reason}");
                }
                lines.Add(string.Empty);

                // ── Checksum integrity ──────────────────────────────────────
                var corrupt = all.Where(a => !a.IsChecksumValid()).ToList();
                lines.Add($"[ DATA INTEGRITY ]");
                lines.Add($"  Checksum failures: {corrupt.Count}");
                if (corrupt.Count > 0)
                    foreach (var c in corrupt)
                        lines.Add($"    !! {c.RecordId} — {c.PatientName}");
                lines.Add(string.Empty);

                lines.Add("==========================================================");
                lines.Add("                        END OF REPORT                    ");
                lines.Add("==========================================================");

                File.WriteAllLines(repFile, lines);

                // Also print to console
                Console.WriteLine();
                foreach (var l in lines) Console.WriteLine(l);
                Console.WriteLine($"\n[INFO] Report saved to: {repFile}");

                _audit.Log("REPORT", $"Generated report: {Path.GetFileName(repFile)}");
            }
            catch (Exception ex)
            {
                _audit.LogError("GenerateReport", ex.Message);
                Console.WriteLine($"[ERROR] Report generation failed: {ex.Message}");
            }
        }
    }
}