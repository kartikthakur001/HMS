using AutoMapper;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Queries;
namespace DoctorMicroservice.Entities
{
	public class MappingProfile : Profile
	{
		public MappingProfile()
		{
			//This will map the data from Doctor Entity to DoctorDto Entity
			CreateMap<Doctor, DoctorDto>().ReverseMap();

           //This will map the data from Schedule Entity to ScheduleDto Entity
			CreateMap<Schedule,ScheduleDto>().ReverseMap();
			
			//This will map the data from UpsertDoctorCommand to Doctor Entity
			CreateMap<UpsertDoctorCommand, Doctor>().ReverseMap();

			//This will map the data from GetDoctorQuery to Doctor Entity
			CreateMap<GetDoctorQuery, Doctor>().ReverseMap();
		}
	}
}
