using AppointmentMicroservice.Repository;
using Common.Enums;
using MediatR;

namespace AppointmentMicroservice.Queries
{
	/// <summary>The start times already booked with a doctor, so a patient can be shown free slots only. Carries no patient data.</summary>
	public sealed record GetBookedTimesQuery(Guid DoctorId) : IRequest<List<DateTime>>;

	public sealed class GetBookedTimesQueryHandler(IAppointmentRepository appointments) : IRequestHandler<GetBookedTimesQuery, List<DateTime>>
	{
		public async Task<List<DateTime>> Handle(GetBookedTimesQuery request, CancellationToken cancellationToken)
		{
			var all = await appointments.GetByDoctorFromDatabaseAsync(request.DoctorId, cancellationToken);
			return all
				.Where(a => a.Status is not (Status.Cancelled or Status.NotBooked))
				.Select(a => a.AppointmentDateTime)
				.ToList();
		}
	}
}
