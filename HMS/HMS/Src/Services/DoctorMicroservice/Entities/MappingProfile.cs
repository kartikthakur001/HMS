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
			CreateMap<Doctor, DoctorDto>().ReverseMap()
			   .ForMember(d => d.Schedules, opt => opt.MapFrom(s => s.Schedules));

			//This will map the data from Schedule Entity to ScheduleDto Entity
			CreateMap<Schedule, ScheduleDto>().ReverseMap();
			CreateMap<BlockedTime, BlockedTimeDto>().ReverseMap();
		}
	}
}
