using MediatR;
using PatientMicroservice.Entities;

namespace PatientMicroservice.Queries
{
	public class GetAllPatientsQuery : IRequest<List<PatientDto>>
	{
	}
}
