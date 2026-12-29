using Common.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatientMicroservice.Commands;
using PatientMicroservice.Entities;
using PatientMicroservice.Queries;

namespace PatientMicroservice.Controllers
{
	// Who can do what:
	//   create record          Patient, once (before an admin has linked them to a record)
	//   list                   Admin: all. Doctor: patients they have or had an appointment with.
	//   view one               Admin, the Patient linked to it, or a Doctor who has or had an appointment with them
	//   update                 the Patient linked to it
	//   remove                 nobody over HTTP (AppPolicies.HardDelete); admin disables the login instead
	//   medical record         Doctor, for their own patients
	//   prescription           Doctor, for their own patients, issued under their own doctor id
	[Authorize]
	[ApiController]
	[Route("Patients")]
	public class PatientController : ControllerBase
	{
		private readonly IMediator _mediator;
		private readonly ICareRelationships _careRelationships;
		private readonly ILogger<PatientController> _logger;

		public PatientController(IMediator mediator, ICareRelationships careRelationships, ILogger<PatientController> logger)
		{
			_logger = logger;
			_mediator = mediator;
			_careRelationships = careRelationships;
		}

		/// <summary>
		/// Register a new patient record. An admin then links it to the patient's login.
		/// </summary>
		/// <param name="command">PatientDetails.</param>
		[Authorize(Roles = AppRoles.Patient)]
		[HttpPost("RegisterPatientAsync")]
		public async Task<IActionResult> RegisterPatientAsync([FromBody] UpsertPatientCommand command, CancellationToken cancellationToken = default)
		{
			if (User.GetPatientId() is not null)
			{
				return Forbid();
			}

			var result = await _mediator.Send(command, cancellationToken);
			return Ok(result);
		}

		/// <summary>
		/// Get All Patients from Database
		/// </summary>
		[Authorize(Roles = AppRoles.AdminOrDoctor)]
		[HttpGet("GetAllPatientsDataAsync")]
		public async Task<List<PatientDto>> GetAllPatientsDataAsync(CancellationToken cancellationToken = default)
		{
			var patients = await _mediator.Send(new GetAllPatientsQuery(), cancellationToken);
			if (User.IsAdmin())
			{
				return patients;
			}

			if (User.GetDoctorId() is not Guid doctorId)
			{
				return [];
			}

			var own = await _careRelationships.GetPatientIdsForDoctorAsync(doctorId, cancellationToken);
			return patients.Where(p => own.Contains(p.PatientId)).ToList();
		}

		/// <summary>
		/// Get Details of a patient
		/// </summary>
		/// <param name="id">patient id</param>
		[Authorize(Roles = AppRoles.All)]
		[HttpGet("{id}/GetPatientDataByIdAsync")]
		public async Task<ActionResult<PatientDto?>> GetPatientDataByIdAsync(Guid id, CancellationToken cancellationToken = default)
		{
			if (!User.IsAdmin() && !User.IsPatientFor(id) && !await IsOwnPatientOfCallingDoctor(id, cancellationToken))
			{
				return Forbid();
			}

			var patient = await _mediator.Send(new GetPatientQuery { PatientId = id }, cancellationToken);
			return patient;
		}

		/// <summary>
		/// update an existing patient Record.
		/// </summary>
		/// <param name="id">patient id</param>
		/// <param name="command">Patient Details.</param>
		[Authorize(Roles = AppRoles.Patient)]
		[HttpPut("UpdatePatientRegistrationAsync")]
		public async Task<IActionResult> UpdatePatientRegistrationAsync(Guid id, UpsertPatientCommand command, CancellationToken cancellationToken = default)
		{
			if (!User.IsPatientFor(id))
			{
				return Forbid();
			}

			command.SetId(id);
			return await SaveAsync(id, command, cancellationToken);
		}

		/// <summary>
		/// Delete an existing patient . Closed over HTTP: records are removed by the scheduled purge after the admin disables the login.
		/// </summary>
		/// <param name="id">patient id</param>
		[Authorize(Policy = AppPolicies.HardDelete)]
		[HttpDelete("{id}/RemovePatientRegistrationAsync")]
		public async Task<IActionResult> RemovePatientRegistrationAsync(Guid id, CancellationToken cancellationToken = default)
		{
			await _mediator.Send(new DeletePatientCommand { PatientId = id }, cancellationToken);
			return Ok("Deleted");
		}

		[Authorize(Roles = AppRoles.Doctor)]
		[HttpPut("AddMedicalRecordAsync")]
		public async Task<IActionResult> AddMedicalRecordAsync([FromBody] AddMedicalRecordCommand command, CancellationToken cancellationToken = default)
		{
			if (!Guid.TryParse(command.PatientID, out var patientId) || !await IsOwnPatientOfCallingDoctor(patientId, cancellationToken))
			{
				return Forbid();
			}

			return await SaveAsync(patientId, command, cancellationToken);
		}

		[Authorize(Roles = AppRoles.Doctor)]
		[HttpPut("AddPrescriptionAsync")]
		public async Task<IActionResult> AddPrescriptionAsync([FromBody] AddPrescriptionCommand command, CancellationToken cancellationToken = default)
		{
			// A doctor can only issue prescriptions in their own name.
			if (!User.IsDoctorFor(command.DoctorId) || !await IsOwnPatientOfCallingDoctor(command.PatientID, cancellationToken))
			{
				return Forbid();
			}

			return await SaveAsync(command.PatientID, command, cancellationToken);
		}

		// The patient and their doctors save the same document. Whoever saves second gets a 409 instead of undoing the first.
		private async Task<IActionResult> SaveAsync<T>(Guid patientId, IRequest<T> command, CancellationToken cancellationToken)
		{
			try
			{
				var result = await _mediator.Send(command, cancellationToken);
				return result is null ? NotFound() : Ok(result);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				_logger.LogWarning(ex, "{Command} for patient {PatientId} refused: the record changed since it was read.", command.GetType().Name, patientId);
				return Conflict("This patient's record changed while you were saving, so nothing was saved. Reload and try again.");
			}
		}

		private async Task<bool> IsOwnPatientOfCallingDoctor(Guid patientId, CancellationToken cancellationToken) =>
			User.IsInRole(AppRoles.Doctor)
			&& User.GetDoctorId() is Guid doctorId
			&& await _careRelationships.IsDoctorsPatientAsync(doctorId, patientId, cancellationToken);
	}
}
