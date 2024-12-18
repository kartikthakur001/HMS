using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Queries
{
	public class GetPatientQuery : IRequest<PatientDto>
	{

        public Guid PatientId { get; set; }
	
	}
}
