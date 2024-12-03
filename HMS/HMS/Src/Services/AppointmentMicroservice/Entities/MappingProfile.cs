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

			//This will map the data from UpsertAppointmentCommand to Appointment Entity
			CreateMap<UpsertAppointmentCommand, Appointment>().ReverseMap();

			//This will map the data from GetAppointmentQuery to Appointment Entity
			CreateMap<GetAppointmentQuery, Appointment>().ReverseMap();
		}
	}
}
