using Common.Authorization;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoctorMicroservice.Controllers
{
    // Who can do what:
    //   create record     Admin (AppPolicies.ManageDirectory)
    //   list / view       any signed-in user (patients need to pick a doctor)
    //   update profile    the Doctor linked to the record
    //   remove            nobody over HTTP (AppPolicies.HardDelete); admin disables the login instead
    //   schedules         the Doctor linked to the record
    [Authorize]
    [ApiController]
    [Route("Doctors")]
    public class DoctorController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DoctorController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Creates a new doctor
        /// </summary>
        /// <param name="command">DoctorDetails.</param>
        [Authorize(Policy = AppPolicies.ManageDirectory)]
        [HttpPost("CreateDoctorRecordAsync")]
        public async Task<IActionResult> CreateDoctorRecordAsync(
            [FromBody] UpsertDoctorCommand command
        )
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>
        /// Get All Doctors from Database
        /// </summary>
        [Authorize(Roles = AppRoles.All)]
        [HttpGet("GetAllDoctorsAsync")]
        public async Task<List<DoctorDto>> GetAllDoctorsAsync()
        {
            var doctors = await _mediator.Send(new GetAllDoctorsQuery());
            return doctors;
        }

        /// <summary>
        /// Get Details of a doctor
        /// </summary>
        /// <param name="id">doctor id</param>
        [Authorize(Roles = AppRoles.All)]
        [HttpGet("{id}/GetDoctorByIdAsync")]
        public async Task<DoctorDto?> GetDoctorByIdAsync(Guid id)
        {
            var doctor = await _mediator.Send(new GetDoctorQuery(id));
            return doctor == null ? null : doctor;
        }

        /// <summary>
        /// update an existing doctor.
        /// </summary>
        /// <param name="id">doctor id</param>
        /// <param name="command">Doctor Details.</param>
        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPut("UpdateDoctorAsync")]
        public async Task<IActionResult> UpdateDoctorAsync(Guid id, UpsertDoctorCommand command)
        {
            if (!User.IsDoctorFor(id))
            {
                return Forbid();
            }

            command.SetDoctorId(id);
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>
        /// Delete an existing doctor . Closed over HTTP: records are removed by the scheduled purge after the admin disables the login.
        /// </summary>
        /// <param name="id">doctor id</param>
        [Authorize(Policy = AppPolicies.HardDelete)]
        [HttpDelete("{id}/DeleteDoctorAsync")]
        public async Task<IActionResult> DeleteDoctorAsync(Guid id)
        {
            await _mediator.Send(new DeleteDoctorCommand { DoctorId = id });
            return Ok("Deleted");
        }

        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPost("AddSchedulesAsync")]
        public async Task<IActionResult> AddSchedulesAsync([FromBody] UpsertScheduleCommand command)
        {
            if (!User.IsDoctorFor(command.DoctorId))
            {
                return Forbid();
            }

            var result = await _mediator.Send(command);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPut("UpdateSchedulesAsync")]
        public async Task<IActionResult> UpdateSchedulesAsync(Guid ScheduleId, UpsertScheduleCommand command)
        {
            // The handler only looks up ScheduleId inside this doctor's own schedule list.
            if (!User.IsDoctorFor(command.DoctorId))
            {
                return Forbid();
            }

            command.SetScheduleId(ScheduleId);
            var result = await _mediator.Send(command);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Roles = AppRoles.Doctor)]
        [HttpDelete("DeleteScheduleAsync")]
        public async Task<IActionResult> DeleteScheduleAsync(Guid ScheduleId, Guid DoctorId)
        {
            if (!User.IsDoctorFor(DoctorId))
            {
                return Forbid();
            }

            await _mediator.Send(new DeleteScheduleCommand { ScheduleId = ScheduleId, DoctorId = DoctorId });
            return Ok("Deleted");
        }
    }
}
