using MediatR;
using AppointmentMicroservice.Entities;

namespace AppointmentMicroservice.Queries
{
	public class GetAllAppointmentsQuery : IRequest<List<AppointmentDto>>
	{
	}
}
