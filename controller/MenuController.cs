using ClinicAppointmentSystem.Models;
using ClinicAppointmentSystem.Services;

namespace ClinicAppointmentSystem.Controllers
{
    public class MenuController
    {
        private readonly FileRepository _repo;
        private readonly Validator _validator;
        private readonly AuditLogger _audit;
        private readonly ReportGenerator _report;

        public MenuController(FileRepository repo, Validator validator,
                              AuditLogger audit, ReportGenerator report)
        {
            _repo      = repo;
            _validator = validator;
            _audit     = audit;
            _report    = report;
        }

        // ════════════════════════════════════════════════════════
        //  MAIN LOOP
        // ════════════════════════════════════════════════════════
        public void Run()
        {
            while (true)
            {
                PrintMenu();
                var choice = ReadLine("Enter choice");

                switch (choice.Trim())
                {
                    case "1": AddAppointment();    break;
                    case "2": ViewAppointments();  break;
                    case "3": SearchAppointments();break;
                    case "4": UpdateAppointment(); break;
                    case "5": DeleteAppointment(); break;
                    case "6": HardDeleteMenu();    break;
                    case "7": _report.GenerateReport(); break;
                    case "8": ViewAuditLog();      break;
                    case "0":
                        Console.WriteLine("\nGoodbye!\n");
                        return;
                    default:
                        Console.WriteLine("[!] Invalid choice. Try again.");
                        _audit.Log("WARN", $"Invalid menu choice: {choice}");
                        break;
                }

                Console.WriteLine("\nPress any key to continue...");
                Console.ReadKey();
                Console.Clear();
            }
        }

        // ════════════════════════════════════════════════════════
        //  MENU DISPLAY
        // ════════════════════════════════════════════════════════
        private void PrintMenu()
        {
            Console.WriteLine("╔══════════════════════════════════════╗");
            Console.WriteLine("║   CLINIC APPOINTMENT SYSTEM          ║");
            Console.WriteLine("╠══════════════════════════════════════╣");
            Console.WriteLine("║  1. Add Appointment                  ║");
            Console.WriteLine("║  2. View All Appointments            ║");
            Console.WriteLine("║  3. Search / Filter                  ║");
            Console.WriteLine("║  4. Update Appointment               ║");
            Console.WriteLine("║  5. Delete Appointment (soft)        ║");
            Console.WriteLine("║  6. Hard Delete Appointment          ║");
            Console.WriteLine("║  7. Generate Report                  ║");
            Console.WriteLine("║  8. View Audit Log                   ║");
            Console.WriteLine("║  0. Exit                             ║");
            Console.WriteLine("╚══════════════════════════════════════╝");
        }

        // ════════════════════════════════════════════════════════
        //  1. ADD
        // ════════════════════════════════════════════════════════
        private void AddAppointment()
        {
            Console.WriteLine("\n── Add New Appointment ──────────────────");

            var appt = new Appointment();

            appt.PatientName = AskValidated("Patient Name",
                v => _validator.ValidatePatientName(v));

            appt.DoctorName = AskValidated("Doctor Name",
                v => _validator.ValidateDoctorName(v));

            appt.AppointmentDate = AskValidated("Date (yyyy-MM-dd)",
                v => _validator.ValidateDate(v));

            appt.AppointmentTime = AskValidated("Time (HH:mm)",
                v => _validator.ValidateTime(v));

            appt.Reason = AskValidated("Reason for Visit",
                v => _validator.ValidateReason(v));

            appt.Status = AskValidatedChoice("Status",
                new[] { "Scheduled", "Completed", "Cancelled" });

            if (_repo.AddAppointment(appt))
                Console.WriteLine($"\n[OK] Appointment added. ID: {appt.RecordId}");
            else
                Console.WriteLine("\n[ERROR] Failed to save appointment.");
        }

        // ════════════════════════════════════════════════════════
        //  2. VIEW ALL
        // ════════════════════════════════════════════════════════
        private void ViewAppointments()
        {
            Console.WriteLine("\n── All Active Appointments ──────────────");
            var list = _repo.GetAll();
            _audit.Log("READ", $"Viewed all records. Count={list.Count}");

            if (list.Count == 0) { Console.WriteLine("  (no records found)"); return; }

            PrintTable(list);
        }

        // ════════════════════════════════════════════════════════
        //  3. SEARCH
        // ════════════════════════════════════════════════════════
        private void SearchAppointments()
        {
            Console.WriteLine("\n── Search / Filter ──────────────────────");
            Console.WriteLine("  1. By Patient Name");
            Console.WriteLine("  2. By Doctor Name");
            Console.WriteLine("  3. By Date");
            Console.WriteLine("  4. By Status");
            var opt = ReadLine("Choose filter");

            var all = _repo.GetAll();
            List<Appointment> results;

            switch (opt.Trim())
            {
                case "1":
                    var pname = ReadLine("Patient name (partial ok)").ToLower();
                    results = all.Where(a => a.PatientName.ToLower().Contains(pname)).ToList();
                    break;
                case "2":
                    var dname = ReadLine("Doctor name (partial ok)").ToLower();
                    results = all.Where(a => a.DoctorName.ToLower().Contains(dname)).ToList();
                    break;
                case "3":
                    var date = ReadLine("Date (yyyy-MM-dd)");
                    results = all.Where(a => a.AppointmentDate == date.Trim()).ToList();
                    break;
                case "4":
                    var status = AskValidatedChoice("Status",
                        new[] { "Scheduled", "Completed", "Cancelled" });
                    results = all.Where(a => a.Status == status).ToList();
                    break;
                default:
                    Console.WriteLine("[!] Invalid filter.");
                    return;
            }

            _audit.Log("READ", $"Search performed. Results={results.Count}");
            Console.WriteLine($"\nFound {results.Count} record(s):");
            if (results.Count > 0) PrintTable(results);
        }

        // ════════════════════════════════════════════════════════
        //  4. UPDATE
        // ════════════════════════════════════════════════════════
        private void UpdateAppointment()
        {
            Console.WriteLine("\n── Update Appointment ───────────────────");
            var id = ReadLine("Enter Record ID").Trim();

            var all  = _repo.GetAll();
            var appt = all.FirstOrDefault(a => a.RecordId == id);

            if (appt == null)
            {
                Console.WriteLine("[!] Record not found.");
                _audit.Log("UPDATE", $"Record not found: {id}");
                return;
            }

            Console.WriteLine($"\nEditing: {appt.PatientName} on {appt.AppointmentDate}");
            Console.WriteLine("(Press ENTER to keep current value)\n");

            appt.PatientName    = AskUpdatable("Patient Name",    appt.PatientName,    v => _validator.ValidatePatientName(v));
            appt.DoctorName     = AskUpdatable("Doctor Name",     appt.DoctorName,     v => _validator.ValidateDoctorName(v));
            appt.AppointmentDate= AskUpdatable("Date",            appt.AppointmentDate,v => _validator.ValidateDate(v));
            appt.AppointmentTime= AskUpdatable("Time",            appt.AppointmentTime,v => _validator.ValidateTime(v));
            appt.Reason         = AskUpdatable("Reason",          appt.Reason,         v => _validator.ValidateReason(v));

            Console.Write($"Status [{appt.Status}]: ");
            var st = Console.ReadLine()?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(st))
            {
                var (ok, err) = _validator.ValidateStatus(st);
                if (ok) appt.Status = st;
                else { Console.WriteLine($"  [!] {err} — keeping original."); }
            }

            if (_repo.UpdateAppointment(appt))
                Console.WriteLine("\n[OK] Appointment updated.");
            else
                Console.WriteLine("\n[ERROR] Update failed.");
        }

        // ════════════════════════════════════════════════════════
        //  5. SOFT DELETE
        // ════════════════════════════════════════════════════════
        private void DeleteAppointment()
        {
            Console.WriteLine("\n── Soft Delete Appointment ──────────────");
            var id = ReadLine("Enter Record ID to deactivate").Trim();

            Console.Write("Confirm soft delete? (yes/no): ");
            if (Console.ReadLine()?.Trim().ToLower() != "yes")
            { Console.WriteLine("Cancelled."); return; }

            if (_repo.SoftDelete(id))
                Console.WriteLine("[OK] Record marked as inactive.");
            else
                Console.WriteLine("[!] Record not found.");
        }

        // ════════════════════════════════════════════════════════
        //  6. HARD DELETE
        // ════════════════════════════════════════════════════════
        private void HardDeleteMenu()
        {
            Console.WriteLine("\n── Hard Delete Appointment ──────────────");
            Console.WriteLine("[WARNING] This permanently removes the record.");
            var id = ReadLine("Enter Record ID to permanently delete").Trim();

            Console.Write("Type DELETE to confirm: ");
            if (Console.ReadLine()?.Trim() != "DELETE")
            { Console.WriteLine("Cancelled."); return; }

            if (_repo.HardDelete(id))
                Console.WriteLine("[OK] Record permanently deleted.");
            else
                Console.WriteLine("[!] Record not found.");
        }

        // ════════════════════════════════════════════════════════
        //  8. VIEW AUDIT LOG
        // ════════════════════════════════════════════════════════
        private void ViewAuditLog()
        {
            Console.WriteLine("\n── Audit Log (last 20 entries) ──────────");
            try
            {
                var lines = File.ReadAllLines(_repo.AuditFilePath);
                var last  = lines.Skip(Math.Max(0, lines.Length - 20));
                foreach (var l in last) Console.WriteLine("  " + l);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Could not read audit log: {ex.Message}");
            }
        }

        // ════════════════════════════════════════════════════════
        //  HELPERS
        // ════════════════════════════════════════════════════════
        private void PrintTable(List<Appointment> list)
        {
            Console.WriteLine();
            Console.WriteLine($"  {"ID",-22} {"Patient",-22} {"Doctor",-20} {"Date",-12} {"Time",-6} {"Status",-12} {"Reason"}");
            Console.WriteLine("  " + new string('-', 110));
            foreach (var a in list)
                Console.WriteLine($"  {a.RecordId,-22} {a.PatientName,-22} {a.DoctorName,-20} {a.AppointmentDate,-12} {a.AppointmentTime,-6} {a.Status,-12} {a.Reason}");
            Console.WriteLine();
        }

        private string ReadLine(string prompt)
        {
            Console.Write($"{prompt}: ");
            return Console.ReadLine() ?? string.Empty;
        }

        private string AskValidated(string label, Func<string, (bool, string)> validate)
        {
            while (true)
            {
                var val = ReadLine(label);
                var (ok, err) = validate(val);
                if (ok) return val.Trim();
                Console.WriteLine($"  [!] {err}");
            }
        }

        private string AskUpdatable(string label, string current, Func<string, (bool, string)> validate)
        {
            Console.Write($"{label} [{current}]: ");
            var input = Console.ReadLine()?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(input)) return current;
            var (ok, err) = validate(input);
            if (ok) return input;
            Console.WriteLine($"  [!] {err} — keeping original.");
            return current;
        }

        private string AskValidatedChoice(string label, string[] options)
        {
            while (true)
            {
                Console.Write($"{label} [{string.Join("/", options)}]: ");
                var val = Console.ReadLine()?.Trim() ?? string.Empty;
                if (options.Contains(val)) return val;
                Console.WriteLine($"  [!] Must be one of: {string.Join(", ", options)}");
            }
        }
    }
}