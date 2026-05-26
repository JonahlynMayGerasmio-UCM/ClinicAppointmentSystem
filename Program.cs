using ClinicAppointmentSystem.Services;
using ClinicAppointmentSystem.Controllers;

namespace ClinicAppointmentSystem
{
    class Program
    {
        static void Main(string[] args)
        {
            var auditLogger = new AuditLogger();
            var fileRepository = new FileRepository(auditLogger);
            var validator = new Validator();
            var reportGenerator = new ReportGenerator(fileRepository, auditLogger);
            var menuController = new MenuController(fileRepository, validator, auditLogger, reportGenerator);

            fileRepository.InitializeStorage();
            auditLogger.Log("SYSTEM", "Application started");

            menuController.Run();

            auditLogger.Log("SYSTEM", "Application exited");
        }
    }
}