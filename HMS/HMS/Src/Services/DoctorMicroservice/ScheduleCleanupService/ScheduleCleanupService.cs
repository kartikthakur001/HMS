using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;

namespace DoctorMicroservice.ScheduleCleanupService
{
    public class ScheduleCleanupService(ILogger<ScheduleCleanupService> logger, IServiceProvider serviceProvider, IDoctorRepository doctorRepository) : BackgroundService
    {
        private readonly ILogger<ScheduleCleanupService> _logger = logger;
        private readonly IServiceProvider _serviceProvider = serviceProvider;

        private readonly IDoctorRepository _doctorRepository = doctorRepository;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await CleanupExpiredSchedulesAsync();
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken); // Run every hour
            }
        }

        private async Task CleanupExpiredSchedulesAsync()
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var doctor = scope.ServiceProvider.GetRequiredService<Doctor>();

                var expiredSchedules = doctor.Schedules.Where(s => s.Date < DateOnly.FromDateTime(DateTime.UtcNow));
                foreach (var schedule in expiredSchedules)
                {
                    doctor.Schedules.Remove(schedule);
                    _logger.LogInformation("Cleaning up expired schedule: {scheduleId}", schedule.ScheduleID);
                }
                await _doctorRepository.UpdateEntitiesAsync(doctor);
            }

            _logger.LogInformation("Expired schedules cleaned up at: {time}", DateTimeOffset.Now);
        }
    }
}