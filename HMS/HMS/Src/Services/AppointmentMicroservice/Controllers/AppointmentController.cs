using MediatR;
using Microsoft.AspNetCore.Mvc;
using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Queries;
using Microsoft.AspNetCore.Authorization;

namespace AppointmentMicroservice.Controllers
{
	[Authorize]
	[ApiController]
	[Route("[controller]")]
	public class AppointmentController : ControllerBase
	{
		private readonly IMediator _mediator;

		public AppointmentController(IMediator mediator)
		{
			_mediator = mediator;
		}
		/// <summary>
		/// Creates a new appointment
		/// </summary>
		/// <param name="command">AppointmentDetails.</param>
		[HttpPost("FixAppointmentAsync")]
		public async Task<IActionResult> FixAppointmentAsync([FromBody] UpsertAppointmentCommand command)
		{
			var result = await _mediator.Send(command);
			return Ok(result);
		}

		/// <summary>
		/// Get All Appointments from Database
		/// </summary>
		[HttpGet("GetAllAppointmentsAsync")]
		public async Task<List<AppointmentDto>> GetAllAppointmentsAsync()
		{
			var appointments = await _mediator.Send(new GetAllAppointmentsQuery());
			return appointments;
		}

		/// <summary>
		/// Get Details of a appointment
		/// </summary>
		/// <param name="id">appointment id</param>
		[HttpGet("{id}/GetAppointmentByIdAsync")]
		public async Task<IActionResult> GetAppointmentByIdAsync(Guid id)
		{
			var appointment = await _mediator.Send(new GetAppointmentQuery { AppointmentId = id });
			if (appointment == null)
			{
				return NotFound();
			}
			return Ok(appointment);
		}

		/// <summary>
		/// update an exisitng appointment.
		/// </summary>
		/// <param name="id">appointment id</param>
		/// <param name="command">Appointment Details.</param>
		[HttpPut("UpdateAppointmentAsync")]
		public async Task<IActionResult> UpdateAppointmentAsync(Guid id,UpsertAppointmentCommand command)
		{
			command.SetId(id);
			var result = await _mediator.Send(command);
			if (result == null)
				return NotFound();
			return Ok(result);
		}

		/// <summary>
		/// Delete an existing appointment.
		/// </summary>
		/// <param name="id">appointment id</param>
		[HttpDelete("{id}/DeleteAppointmentAsync")]
		public async Task<IActionResult> DeleteAppointmentAsync(Guid id)
		{
			await _mediator.Send(new DeleteAppointmentCommand { AppointmentId = id });
			return Ok("Deleted");
		}

	}
}




