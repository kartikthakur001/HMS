using MediatR;
using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Queries
{
	public class GetDoctorQuery : IRequest<DoctorDto>
	{
        public Guid DoctorId { get; set; }
		public GetDoctorQuery(Guid Id)
		{
			DoctorId = Id;
		}
	
	}
}
