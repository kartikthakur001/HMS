using AutoMapper;
namespace AppointmentMicroservice.Entities
{
    // Mapping profile for AutoMapper
    public class MappingProfile : Profile
    {
        // Constructor to define the mapping configuration
        public MappingProfile()
        {
            // Create a map between Appointment and AppointmentDto and enable reverse mapping
            CreateMap<Appointment, AppointmentDto>().ReverseMap();
        }
    }
}
