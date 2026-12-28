using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Queries;
using Common.Authorization;
using Common.IntegrationEvents;
using Common.Scheduling;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppointmentMicroservice.Controllers
{
	// Who can do what:
	//   book                 Patient, for their own linked patient record only, never with a disabled doctor
	//   list / view          Admin: all. Patient: own. Doctor: appointments with them.
	//   update (status etc.) Doctor, for appointments with them; patient and doctor can't be changed
	//   cancel               Patient: own. Doctor: appointments with them. Notifies the other party.
	//   delete               Patient: own. Doctor: appointments with them. Removes the record, notifies nobody.
	// Admin never writes here unless impersonating a patient or doctor.
	[Authorize]
	[ApiController]
	[Route("Appointments")]
	public class AppointmentController : ControllerBase
	{
		private readonly IMediator _mediator;
		private readonly IDisabledRecordLookup _disabledRecords;

		public AppointmentController(IMediator mediator, IDisabledRecordLookup disabledRecords)
		{
			_mediator = mediator;
			_disabledRecords = disabledRecords;
		}

		/// <summary>
		/// Creates a new appointment
		/// </summary>
		/// <param name="command">AppointmentDetails.</param>
		[Authorize(Roles = AppRoles.Patient)]
		[HttpPost("FixAppointmentAsync")]
		public async Task<IActionResult> FixAppointmentAsync([FromBody] UpsertAppointmentCommand command, CancellationToken cancellationToken = default)
		{
			// The upsert handler would overwrite an existing appointment, so this endpoint only ever creates.
			command.SetId(Guid.Empty);
			// A booking always starts as Booked; any other status is the doctor's to set.
			command.Status = nameof(Common.Enums.Status.Booked);

			if (!User.IsPatientFor(command.PatientID))
			{
				return Forbid();
			}

			if ((await _disabledRecords.GetDisabledDoctorIdsAsync(cancellationToken)).Contains(command.DoctorID))
			{
				return BadRequest("This doctor isn't taking bookings.");
			}

			return await SendBooking(command, cancellationToken);
		}

		/// <summary>
		/// Get All Appointments visible to the caller
		/// </summary>
		[Authorize(Roles = AppRoles.All)]
		[HttpGet("GetAllAppointmentsAsync")]
		public async Task<List<AppointmentDto>> GetAllAppointmentsAsync(CancellationToken cancellationToken = default)
		{
			var appointments = await _mediator.Send(new GetAllAppointmentsQuery { }, cancellationToken);

			// Filtered after the read: the query already loads every appointment, so this adds no extra I/O.
			return appointments.Where(CanSee).ToList();
		}

		/// <summary>
		/// A doctor's visits still open to book, by day, with taken ones marked. No patient is named.
		/// </summary>
		/// <param name="doctorId">doctor id</param>
		/// <param name="patientId">the caller's own patient record, to mark days they've already booked</param>
		[Authorize(Roles = AppRoles.Patient)]
		[HttpGet("SlotsAsync")]
		public async Task<IActionResult> SlotsAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default)
		{
			if (!User.IsPatientFor(patientId))
			{
				return Forbid();
			}

			if ((await _disabledRecords.GetDisabledDoctorIdsAsync(cancellationToken)).Contains(doctorId))
			{
				return NotFound();
			}

			var days = await _mediator.Send(new GetDoctorSlotsQuery(doctorId, patientId), cancellationToken);
			return days is null ? NotFound() : Ok(days);
		}

		/// <summary>
		/// Get Details of a appointment
		/// </summary>
		/// <param name="id">appointment id</param>
		[Authorize(Roles = AppRoles.All)]
		[HttpGet("{id}/GetAppointmentByIdAsync")]
		public async Task<IActionResult> GetAppointmentByIdAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var appointment = await _mediator.Send(new GetAppointmentQuery { AppointmentId = id }, cancellationToken);
			if (appointment == null)
			{
				return NotFound();
			}

			return CanSee(appointment) ? Ok(appointment) : Forbid();
		}

		/// <summary>
		/// update an exisitng appointment.
		/// </summary>
		/// <param name="id">appointment id</param>
		/// <param name="command">Appointment Details.</param>
		[Authorize(Roles = AppRoles.Doctor)]
		[HttpPut("UpdateAppointmentAsync")]
		public async Task<IActionResult> UpdateAppointmentAsync(Guid id, UpsertAppointmentCommand command, CancellationToken cancellationToken = default)
		{
			var existing = await _mediator.Send(new GetAppointmentQuery { AppointmentId = id }, cancellationToken);
			if (existing == null)
			{
				return NotFound();
			}

			// The doctor must own the appointment now, and can't move it to another doctor or another patient.
			// Changing the patient would let a doctor open any record, because an appointment is what grants access.
			if (!User.IsDoctorFor(existing.DoctorID)
				|| command.DoctorID != existing.DoctorID
				|| command.PatientID != existing.PatientID)
			{
				return Forbid();
			}

			command.SetId(id);
			return await SendBooking(command, cancellationToken);
		}

		/// <summary>
		/// Cancel a booked appointment. It stays on record with status Cancelled, and the other party gets a live notice:
		/// the patient when the doctor cancels, the doctor when the patient cancels. Cancelling twice is harmless.
		/// </summary>
		/// <param name="id">appointment id</param>
		/// <param name="request">Optional note for the other party.</param>
		[Authorize(Roles = AppRoles.PatientOrDoctor)]
		[HttpPost("{id}/CancelAsync")]
		public async Task<IActionResult> CancelAppointmentAsync(Guid id, [FromBody] CancelAppointmentRequest? request, CancellationToken cancellationToken = default)
		{
			var existing = await _mediator.Send(new GetAppointmentQuery { AppointmentId = id }, cancellationToken);
			if (existing == null)
			{
				return NotFound();
			}

			// Who cancelled comes from the token, so a patient can't send a notice that claims to be from the doctor.
			CancelledBy cancelledBy;
			if (User.IsDoctorFor(existing.DoctorID))
			{
				cancelledBy = CancelledBy.Doctor;
			}
			else if (User.IsPatientFor(existing.PatientID))
			{
				cancelledBy = CancelledBy.Patient;
			}
			else
			{
				return Forbid();
			}

			try
			{
				var result = await _mediator.Send(new CancelAppointmentCommand { AppointmentId = id, CancelledBy = cancelledBy, Note = request?.Note }, cancellationToken);
				return result switch
				{
					CancelAppointmentResult.NotFound => NotFound(),
					CancelAppointmentResult.AlreadyCancelled => Ok("Already cancelled"),
					CancelAppointmentResult.NotCancellable => BadRequest("Only a booked or waiting appointment can be cancelled."),
					_ => Ok("Cancelled"),
				};
			}
			catch (DbUpdateConcurrencyException)
			{
				return Conflict("The appointment changed while you were cancelling it. Reload and try again.");
			}
		}

		/// <summary>
		/// Cancel (delete) an existing appointment.
		/// </summary>
		/// <param name="id">appointment id</param>
		[Authorize(Roles = AppRoles.PatientOrDoctor)]
		[HttpDelete("{id}/DeleteAppointmentAsync")]
		public async Task<IActionResult> DeleteAppointmentAsync(Guid id, CancellationToken cancellationToken = default)
		{
			var existing = await _mediator.Send(new GetAppointmentQuery { AppointmentId = id }, cancellationToken);
			if (existing == null)
			{
				return NotFound();
			}

			if (!User.IsPatientFor(existing.PatientID) && !User.IsDoctorFor(existing.DoctorID))
			{
				return Forbid();
			}

			await _mediator.Send(new DeleteAppointmentCommand { AppointmentId = id }, cancellationToken);
			return Ok("Deleted");
		}

		private async Task<IActionResult> SendBooking(UpsertAppointmentCommand command, CancellationToken cancellationToken)
		{
			try
			{
				return Ok(await _mediator.Send(command, cancellationToken));
			}
			catch (BookingRefusedException refused)
			{
				return Conflict(refused.Message);
			}
		}

		private bool CanSee(AppointmentDto appointment) =>
			User.IsAdmin() || User.IsPatientFor(appointment.PatientID) || User.IsDoctorFor(appointment.DoctorID);
	}
}
