namespace ClinicAppointmentSystem.Services
{
    public class AuditLogger
    {
        private readonly string _auditFile;

        public AuditLogger()
        {
            var dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            _auditFile = Path.Combine(dataDir, "audit.log");
        }

        public void Log(string action, string details)
        {
            try
            {
                var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {action,-10} | {details}";
                File.AppendAllText(_auditFile, entry + Environment.NewLine);
            }
            catch
            {
                // Silently fail — audit must never crash the main app
            }
        }

        public void LogError(string context, string error)
        {
            Log("ERROR", $"[{context}] {error}");
        }
    }
}