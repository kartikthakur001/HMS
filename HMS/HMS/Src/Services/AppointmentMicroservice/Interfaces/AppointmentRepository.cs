using AppointmentMicroservice.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using DoctorClient;
namespace AppointmentMicroservice.Interfaces
{
	public class AppointmentRepository : IAppointmentRepository
	{
		private readonly CosmosDbContext _dbContext;
		private readonly IMediator _mediator;
		private readonly IDoctorServiceClient _doctorServiceClient;
		public AppointmentRepository(CosmosDbContext dbContext,IMediator mediator,IDoctorServiceClient doctorServiceClient)
		{
			_dbContext = dbContext;
			_mediator = mediator;
            _doctorServiceClient = doctorServiceClient;
		}
		public async Task<bool> AddEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default)
		{
			_dbContext.Entry(appointment).Property("CreatedAt").CurrentValue = DateTime.UtcNow;

			var e =  _doctorServiceClient.GetDoctorByIdAsync(appointment.DoctorID , cancellationToken);
			if(e is not null)
			{
            await _dbContext.Appointments.AddAsync(appointment);
			}
			await _dbContext.SaveChangesAsync(cancellationToken);
			return true;
		}

		public async Task DeleteAsync(Guid id)
		{
			var ans = await _dbContext.Appointments.Where(s => s.AppointmentID == id).FirstOrDefaultAsync();

			if (ans is not null)
			{
				_dbContext.Appointments.Remove(ans);
				await _dbContext.SaveChangesAsync();
			}
			else
			{
				throw new Exception("AppointmentID not Found");
			}
		}

		public async Task<List<Appointment>> GetAllAppointmentsAsync()
		{
			return await _dbContext.Appointments.ToListAsync();
		}

		public async Task<Appointment?> GetByAppointmentIdAsync(Guid id)
		{
		   var appointment = await _dbContext.Appointments.Where(x => x.AppointmentID == id).FirstOrDefaultAsync(); // Simulated database fetch
           return appointment;
		}

		public async Task<bool> UpdateEntitiesAsync(Appointment appointment, CancellationToken cancellationToken = default)
		{
			_dbContext.Appointments.Update(appointment);
			await _dbContext.SaveChangesAsync(cancellationToken);
			//await _mediator.TriggerDomainEventsAsync(_dbContext, cancellationToken);
			return true;
		}
	}
}
