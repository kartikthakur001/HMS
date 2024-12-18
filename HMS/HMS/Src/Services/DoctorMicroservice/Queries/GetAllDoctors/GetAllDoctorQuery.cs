using MediatR;
using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Queries
{
	public class GetAllDoctorsQuery : IRequest<List<DoctorDto>>
	{
	}
}
