using AutoMapper;
using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Queries;
namespace AppointmentMicroservice.Entities
{
	public class MappingProfile : Profile
	{
		public MappingProfile()
		{
			//This will map the data from Appointment Entity to AppointmentDto Entity
			CreateMap<Appointment, AppointmentDto>().ReverseMap();
		}
	}
}
