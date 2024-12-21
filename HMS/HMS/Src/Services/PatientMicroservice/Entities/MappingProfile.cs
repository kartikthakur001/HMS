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

			CreateMap<MedicineDetail, MedicineDetailDto>().ReverseMap();

			CreateMap<Prescription, PrescriptionDto>().ReverseMap();

		}
	}
}
