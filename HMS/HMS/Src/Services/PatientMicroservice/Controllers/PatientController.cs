using Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientMicroservice.Commands;
using PatientMicroservice.Entities;
using PatientMicroservice.Queries;

namespace PatientMicroservice.Controllers
{
	// Who can do what:
	//   create record          Patient, once (before an admin has linked them to a record)
	//   list                   Admin, Doctor
	//   view one               Admin, Doctor, or the Patient linked to it
	//   update                 the Patient linked to it
	//   remove                 nobody over HTTP (AppPolicies.HardDelete); admin disables the login instead
	//   medical record         Doctor
	//   prescription           Doctor, issued under their own doctor id
	// Doctors are not yet limited to their own patients; see the PR description.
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
		/// Register a new patient record. An admin then links it to the patient's login.
		/// </summary>
		/// <param name="command">PatientDetails.</param>
		[Authorize(Roles = AppRoles.Patient)]
		[HttpPost("RegisterPatientAsync")]
		public async Task<IActionResult> RegisterPatientAsync([FromBody] UpsertPatientCommand command)
		{
			if (User.GetPatientId() is not null)
			{
				return Forbid();
			}

			var result = await _mediator.Send(command);
			return Ok(result);
		}

		/// <summary>
		/// Get All Patients from Database
		/// </summary>
		[Authorize(Roles = AppRoles.AdminOrDoctor)]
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
		[Authorize(Roles = AppRoles.All)]
		[HttpGet("{id}/GetPatientDataByIdAsync")]
		public async Task<ActionResult<PatientDto?>> GetPatientDataByIdAsync(Guid id)
		{
			if (!User.IsAdmin() && !User.IsInRole(AppRoles.Doctor) && !User.IsPatientFor(id))
			{
				return Forbid();
			}

			var patient = await _mediator.Send(new GetPatientQuery { PatientId = id });
			return patient;
		}

		/// <summary>
		/// update an existing patient Record.
		/// </summary>
		/// <param name="id">patient id</param>
		/// <param name="command">Patient Details.</param>
		[Authorize(Roles = AppRoles.Patient)]
		[HttpPut("UpdatePatientRegistrationAsync")]
		public async Task<IActionResult> UpdatePatientRegistrationAsync(Guid id, UpsertPatientCommand command)
		{
			if (!User.IsPatientFor(id))
			{
				return Forbid();
			}

			command.SetId(id);
			var result = await _mediator.Send(command);
			return Ok(result);
		}

		/// <summary>
		/// Delete an existing patient . Closed over HTTP: records are removed by the scheduled purge after the admin disables the login.
		/// </summary>
		/// <param name="id">patient id</param>
		[Authorize(Policy = AppPolicies.HardDelete)]
		[HttpDelete("{id}/RemovePatientRegistrationAsync")]
		public async Task<IActionResult> RemovePatientRegistrationAsync(Guid id)
		{
			await _mediator.Send(new DeletePatientCommand { PatientId = id });
			return Ok("Deleted");
		}

		[Authorize(Roles = AppRoles.Doctor)]
		[HttpPut("AddMedicalRecordAsync")]
		public async Task<IActionResult> AddMedicalRecordAsync([FromBody] AddMedicalRecordCommand command)
		{
			var result = await _mediator.Send(command);
			return result == null ? NotFound() : Ok(result);
		}

		[Authorize(Roles = AppRoles.Doctor)]
		[HttpPut("AddPrescriptionAsync")]
		public async Task<IActionResult> AddPrescriptionAsync([FromBody] AddPrescriptionCommand command)
		{
			// A doctor can only issue prescriptions in their own name.
			if (!User.IsDoctorFor(command.DoctorId))
			{
				return Forbid();
			}

			var result = await _mediator.Send(command);
			return result == null ? NotFound() : Ok(result);
		}
	}
}
