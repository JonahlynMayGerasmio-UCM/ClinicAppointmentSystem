namespace ClinicAppointmentSystem.Models
{
    public class Appointment
    {
        public string RecordId { get; set; } = string.Empty;

        // Domain fields
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string AppointmentDate { get; set; } = string.Empty; // yyyy-MM-dd
        public string AppointmentTime { get; set; } = string.Empty; // HH:mm
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled

        // Required metadata
        public string CreatedAt { get; set; } = string.Empty;
        public string UpdatedAt { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public string Checksum { get; set; } = string.Empty;

        public string ToCsv()
        {
            return string.Join("|", new[]
            {
                RecordId,
                Escape(PatientName),
                Escape(DoctorName),
                AppointmentDate,
                AppointmentTime,
                Escape(Reason),
                Status,
                CreatedAt,
                UpdatedAt,
                IsActive.ToString(),
                Checksum
            });
        }

        public static Appointment? FromCsv(string line)
        {
            var parts = line.Split('|');
            if (parts.Length < 11) return null;

            return new Appointment
            {
                RecordId        = parts[0],
                PatientName     = Unescape(parts[1]),
                DoctorName      = Unescape(parts[2]),
                AppointmentDate = parts[3],
                AppointmentTime = parts[4],
                Reason          = Unescape(parts[5]),
                Status          = parts[6],
                CreatedAt       = parts[7],
                UpdatedAt       = parts[8],
                IsActive        = bool.Parse(parts[9]),
                Checksum        = parts[10]
            };
        }

        public string ComputeChecksum()
        {
            var raw = $"{RecordId}{PatientName}{DoctorName}{AppointmentDate}{AppointmentTime}{Reason}{Status}";
            int hash = 0;
            foreach (char c in raw) hash = (hash * 31 + c) & 0x7FFFFFFF;
            return hash.ToString("X8");
        }

        public bool IsChecksumValid() => Checksum == ComputeChecksum();

        private static string Escape(string s) => s.Replace("|", "\\pipe").Replace("\n", "\\n");
        private static string Unescape(string s) => s.Replace("\\pipe", "|").Replace("\\n", "\n");
    }
}