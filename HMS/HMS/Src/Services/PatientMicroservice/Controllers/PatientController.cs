using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientMicroservice.Commands;
using PatientMicroservice.Entities;
using PatientMicroservice.Queries;

namespace PatientMicroservice.Controllers
{
	[Authorize]
	[ApiController]
	[Route("Patients")]
	public class PatientController : ControllerBase
	{

		private readonly IMediator _mediator;

		public PatientController(IMediator mediator)
		{
			_mediator = mediator;
		}
		/// <summary>
		/// Creates a new patient
		/// </summary>
		/// <param name="command">PatientDetails.</param>
		[HttpPost("RegisterPatientAsync")]
		public async Task<IActionResult> RegisterPatientAsync([FromBody] UpsertPatientCommand command)
		{
			var result = await _mediator.Send(command);
			return Ok(result);
		}

		/// <summary>
		/// Get All Patients from Database
		/// </summary>
		[HttpGet("GetAllPatientsDataAsync")]
		public async Task<List<PatientDto>> GetAllPatientsDataAsync()
		{
			var patients = await _mediator.Send(new GetAllPatientsQuery());
			return patients;
		}

		/// <summary>
		/// Get Details of a patient
		/// </summary>
		/// <param name="id">patient id</param>
		[HttpGet("{id}/GetPatientDataByIdAsync")]
		public async Task<IActionResult> GetPatientDataByIdAsync(Guid id)
		{
			var patient = await _mediator.Send(new GetPatientQuery {PatientId = id });
			return patient == null ? NotFound() : Ok(patient);

		}

		/// <summary>
		/// update an existing patient.
		/// </summary>
		/// <param name="id">patient id</param>
		/// <param name="command">Patient Details.</param>
		[HttpPut("UpdatePatientRegistrationAsync")]
		public async Task<IActionResult> UpdatePatientRegistrationAsync(Guid id,UpsertPatientCommand command)
		{
			command.SetId(id);
			var result = await _mediator.Send(command);
			return result == null ? NotFound() : Ok(result);
		}

		/// <summary>
		/// Delete an existing patient.
		/// </summary>
		/// <param name="id">patient id</param>
		[HttpDelete("{id}/RemovePatientRegistrationAsync")]
		public async Task<IActionResult> RemovePatientRegistrationAsync(Guid id)
		{
			await _mediator.Send(new DeletePatientCommand { PatientId = id });
			return Ok("Deleted");
		}

		[HttpPut("AddMedicalRecordAsync")]
		public async Task<IActionResult> AddMedicalRecordAsync([FromBody] AddMedicalRecordCommand command)
		{
			var result = await _mediator.Send(command);
			return result == null ? NotFound() : Ok(result);
		}

		[HttpPut("AddPrescriptionAsync")]
		public async Task<IActionResult> AddPrescriptionAsync([FromBody] AddPrescriptionCommand command)
		{
			var result = await _mediator.Send(command);
			return result == null ? NotFound() : Ok(result);
		}
	}
}
