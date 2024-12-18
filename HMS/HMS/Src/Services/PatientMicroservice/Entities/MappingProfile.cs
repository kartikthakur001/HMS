using AutoMapper;
using PatientMicroservice.Commands;
using PatientMicroservice.Queries;
namespace PatientMicroservice.Entities
{
	public class MappingProfile : Profile
	{
		public MappingProfile()
		{
			//This will map the data from Patient Entity to PatientDto Entity
			CreateMap<Patient, PatientDto>().ReverseMap();

			//This will map the data from UpsertPatientCommand to Patient Entity
			CreateMap<UpsertPatientCommand, Patient>().ReverseMap();

			//This will map the data from GetPatientQuery to Patient Entity
			CreateMap<GetPatientQuery, Patient>().ReverseMap();

			CreateMap<MedicineDetail, MedicineDetailDto>().ReverseMap();

		}
	}
}
