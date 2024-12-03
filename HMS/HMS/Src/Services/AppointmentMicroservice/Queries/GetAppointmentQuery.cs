using MediatR;
using AppointmentMicroservice.Entities;

namespace AppointmentMicroservice.Queries
{
	public class GetAppointmentQuery : IRequest<AppointmentDto>
	{

        public Guid AppointmentId { get; set; }
	
	}
}
