namespace ClinicAppointmentSystem.Services
{
    public class Validator
    {
        public (bool IsValid, string Error) ValidatePatientName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return (false, "Patient name cannot be empty.");
            if (name.Trim().Length < 2)
                return (false, "Patient name must be at least 2 characters.");
            if (name.Trim().Length > 100)
                return (false, "Patient name cannot exceed 100 characters.");
            return (true, string.Empty);
        }

        public (bool IsValid, string Error) ValidateDoctorName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return (false, "Doctor name cannot be empty.");
            if (name.Trim().Length < 2)
                return (false, "Doctor name must be at least 2 characters.");
            return (true, string.Empty);
        }

        public (bool IsValid, string Error) ValidateDate(string date)
        {
            if (string.IsNullOrWhiteSpace(date))
                return (false, "Date cannot be empty.");
            if (!DateTime.TryParseExact(date.Trim(), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out _))
                return (false, "Date must be in yyyy-MM-dd format (e.g. 2025-06-15).");
            return (true, string.Empty);
        }

        public (bool IsValid, string Error) ValidateTime(string time)
        {
            if (string.IsNullOrWhiteSpace(time))
                return (false, "Time cannot be empty.");
            if (!TimeSpan.TryParseExact(time.Trim(), "hh\\:mm",
                System.Globalization.CultureInfo.InvariantCulture, out _))
                return (false, "Time must be in HH:mm format (e.g. 09:30).");
            return (true, string.Empty);
        }

        public (bool IsValid, string Error) ValidateReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return (false, "Reason cannot be empty.");
            if (reason.Trim().Length > 300)
                return (false, "Reason cannot exceed 300 characters.");
            return (true, string.Empty);
        }

        public (bool IsValid, string Error) ValidateStatus(string status)
        {
            var valid = new[] { "Scheduled", "Completed", "Cancelled" };
            if (!valid.Contains(status))
                return (false, $"Status must be one of: {string.Join(", ", valid)}");
            return (true, string.Empty);
        }
    }
}