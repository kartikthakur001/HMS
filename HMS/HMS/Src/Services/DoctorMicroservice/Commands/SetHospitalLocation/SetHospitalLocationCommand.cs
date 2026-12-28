using MediatR;

namespace DoctorMicroservice.Commands
{
	/// <summary>
	/// Replaces where a doctor's hospital is; a value left out is cleared. Latitude and longitude go together.
	/// </summary>
	public class SetHospitalLocationCommand : BaseCommand, IRequest<bool>
	{
		public double? Latitude { get; init; }
		public double? Longitude { get; init; }
		public string? City { get; init; }
		public string? PinCode { get; init; }
	}
}
