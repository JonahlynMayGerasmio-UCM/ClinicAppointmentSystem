using ClinicAppointmentSystem.Models;

namespace ClinicAppointmentSystem.Services
{
    public class FileRepository
    {
        private readonly string _dataDir;
        private readonly string _appointmentsFile;
        private readonly string _auditFile;
        private readonly AuditLogger _audit;

        public FileRepository(AuditLogger audit)
        {
            _audit = audit;
            _dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            _appointmentsFile = Path.Combine(_dataDir, "appointments.dat");
            _auditFile = Path.Combine(_dataDir, "audit.log");
        }

        // ── 1. Initialize Storage ──────────────────────────────────────────
        public void InitializeStorage()
        {
            try
            {
                if (!Directory.Exists(_dataDir))
                {
                    Directory.CreateDirectory(_dataDir);
                    Console.WriteLine("[INIT] Data directory created.");
                }
                if (!File.Exists(_appointmentsFile))
                {
                    File.WriteAllText(_appointmentsFile, string.Empty);
                    Console.WriteLine("[INIT] Appointments file created.");
                }
                if (!File.Exists(_auditFile))
                {
                    File.WriteAllText(_auditFile, string.Empty);
                }
            }
            catch (Exception ex)
            {
                _audit.LogError("InitializeStorage", ex.Message);
                Console.WriteLine($"[ERROR] Could not initialize storage: {ex.Message}");
            }
        }

        // ── 2. Generate unique ID ──────────────────────────────────────────
        public string GenerateId()
        {
            return "APT-" + DateTime.Now.ToString("yyyyMMddHHmmssfff");
        }

        // ── 3. Add Record ──────────────────────────────────────────────────
        public bool AddAppointment(Appointment appt)
        {
            try
            {
                appt.RecordId  = GenerateId();
                appt.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                appt.UpdatedAt = appt.CreatedAt;
                appt.IsActive  = true;
                appt.Checksum  = appt.ComputeChecksum();

                File.AppendAllText(_appointmentsFile, appt.ToCsv() + Environment.NewLine);
                _audit.Log("ADD", $"RecordId={appt.RecordId} Patient={appt.PatientName}");
                return true;
            }
            catch (Exception ex)
            {
                _audit.LogError("AddAppointment", ex.Message);
                return false;
            }
        }

        // ── 4. Read All Records ────────────────────────────────────────────
        public List<Appointment> GetAll(bool includeInactive = false)
        {
            var list = new List<Appointment>();
            try
            {
                if (!File.Exists(_appointmentsFile)) return list;

                var lines = File.ReadAllLines(_appointmentsFile);
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var appt = Appointment.FromCsv(line);
                    if (appt == null)
                    {
                        _audit.LogError("GetAll", $"Malformed record: {line[..Math.Min(40, line.Length)]}");
                        continue;
                    }
                    if (!appt.IsChecksumValid())
                        _audit.Log("WARN", $"Checksum mismatch for {appt.RecordId}");
                    if (includeInactive || appt.IsActive)
                        list.Add(appt);
                }
            }
            catch (Exception ex)
            {
                _audit.LogError("GetAll", ex.Message);
            }
            return list;
        }

        // ── 5. Update Record ───────────────────────────────────────────────
        public bool UpdateAppointment(Appointment updated)
        {
            try
            {
                var all = GetAll(includeInactive: true);
                var idx = all.FindIndex(a => a.RecordId == updated.RecordId);
                if (idx < 0) return false;

                updated.UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                updated.Checksum  = updated.ComputeChecksum();
                all[idx] = updated;

                WriteAll(all);
                _audit.Log("UPDATE", $"RecordId={updated.RecordId} Patient={updated.PatientName}");
                return true;
            }
            catch (Exception ex)
            {
                _audit.LogError("UpdateAppointment", ex.Message);
                return false;
            }
        }

        // ── 6. Soft Delete ─────────────────────────────────────────────────
        public bool SoftDelete(string recordId)
        {
            try
            {
                var all = GetAll(includeInactive: true);
                var appt = all.FirstOrDefault(a => a.RecordId == recordId);
                if (appt == null) return false;

                appt.IsActive  = false;
                appt.UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                appt.Checksum  = appt.ComputeChecksum();

                WriteAll(all);
                _audit.Log("DELETE", $"SoftDelete RecordId={recordId}");
                return true;
            }
            catch (Exception ex)
            {
                _audit.LogError("SoftDelete", ex.Message);
                return false;
            }
        }

        // ── 7. Hard Delete ─────────────────────────────────────────────────
        public bool HardDelete(string recordId)
        {
            try
            {
                var all = GetAll(includeInactive: true);
                var before = all.Count;
                all.RemoveAll(a => a.RecordId == recordId);
                if (all.Count == before) return false;

                WriteAll(all);
                _audit.Log("DELETE", $"HardDelete RecordId={recordId}");
                return true;
            }
            catch (Exception ex)
            {
                _audit.LogError("HardDelete", ex.Message);
                return false;
            }
        }

        // ── Helper: rewrite entire file ────────────────────────────────────
        private void WriteAll(List<Appointment> records)
        {
            var lines = records.Select(r => r.ToCsv());
            File.WriteAllLines(_appointmentsFile, lines);
        }

        // ── Audit log path for report ──────────────────────────────────────
        public string AuditFilePath => _auditFile;
        public string DataDirectory => _dataDir;
    }
}