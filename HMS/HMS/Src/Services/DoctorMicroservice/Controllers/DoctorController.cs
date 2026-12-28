using Common.Authorization;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoctorMicroservice.Controllers
{
    // Who can do what:
    //   create record     Admin (AppPolicies.ManageDirectory)
    //   list / view       any signed-in user (patients need to pick a doctor); doctors whose login is
    //                     disabled are hidden from everyone but Admin
    //   update profile    the Doctor linked to the record
    //   hospital location Admin (AppPolicies.ManageDirectory)
    //   remove            nobody over HTTP (AppPolicies.HardDelete); admin disables the login instead
    //   schedules         the Doctor linked to the record
    //   visit fees        the Doctor linked to the record
    //   blocked time      the Doctor linked to the record
    [Authorize]
    [ApiController]
    [Route("Doctors")]
    public class DoctorController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IDisabledRecordLookup _disabledRecords;

        public DoctorController(IMediator mediator, IDisabledRecordLookup disabledRecords)
        {
            _mediator = mediator;
            _disabledRecords = disabledRecords;
        }

        /// <summary>
        /// Creates a new doctor
        /// </summary>
        /// <param name="command">DoctorDetails.</param>
        [Authorize(Policy = AppPolicies.ManageDirectory)]
        [HttpPost("CreateDoctorRecordAsync")]
        public async Task<IActionResult> CreateDoctorRecordAsync(
            [FromBody] UpsertDoctorCommand command, CancellationToken cancellationToken = default
        )
        {
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Get All Doctors from Database
        /// </summary>
        [Authorize(Roles = AppRoles.All)]
        [HttpGet("GetAllDoctorsAsync")]
        public async Task<List<DoctorDto>> GetAllDoctorsAsync(CancellationToken cancellationToken = default)
        {
            var doctors = await _mediator.Send(new GetAllDoctorsQuery(), cancellationToken);
            if (User.IsAdmin())
            {
                return doctors;
            }

            var disabled = await _disabledRecords.GetDisabledDoctorIdsAsync(cancellationToken);
            return doctors.Where(d => !disabled.Contains(d.DoctorID)).ToList();
        }

        /// <summary>
        /// Get Details of a doctor
        /// </summary>
        /// <param name="id">doctor id</param>
        [Authorize(Roles = AppRoles.All)]
        [HttpGet("{id}/GetDoctorByIdAsync")]
        public async Task<DoctorDto?> GetDoctorByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (!User.IsAdmin() && (await _disabledRecords.GetDisabledDoctorIdsAsync(cancellationToken)).Contains(id))
            {
                // Same answer as an unknown doctor, so booking through the appointment service fails too.
                return null;
            }

            var doctor = await _mediator.Send(new GetDoctorQuery(id), cancellationToken);
            return doctor == null ? null : doctor;
        }

        /// <summary>
        /// update an existing doctor.
        /// </summary>
        /// <param name="id">doctor id</param>
        /// <param name="command">Doctor Details.</param>
        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPut("UpdateDoctorAsync")]
        public async Task<IActionResult> UpdateDoctorAsync(Guid id, UpsertDoctorCommand command, CancellationToken cancellationToken = default)
        {
            if (!User.IsDoctorFor(id))
            {
                return Forbid();
            }

            command.SetDoctorId(id);
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }

        /// <summary>
        /// Saves or clears where a doctor's hospital is, used to list the nearest doctors first.
        /// </summary>
        [Authorize(Policy = AppPolicies.ManageDirectory)]
        [HttpPut("SetHospitalLocationAsync")]
        public async Task<IActionResult> SetHospitalLocationAsync(Guid id, SetHospitalLocationCommand command, CancellationToken cancellationToken = default)
        {
            command.SetDoctorId(id);
            return await _mediator.Send(command, cancellationToken) ? Ok(true) : NotFound();
        }

        /// <summary>
        /// Delete an existing doctor . Closed over HTTP: records are removed by the scheduled purge after the admin disables the login.
        /// </summary>
        /// <param name="id">doctor id</param>
        [Authorize(Policy = AppPolicies.HardDelete)]
        [HttpDelete("{id}/DeleteDoctorAsync")]
        public async Task<IActionResult> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await _mediator.Send(new DeleteDoctorCommand { DoctorId = id }, cancellationToken);
            return Ok("Deleted");
        }

        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPost("AddSchedulesAsync")]
        public async Task<IActionResult> AddSchedulesAsync([FromBody] UpsertScheduleCommand command, CancellationToken cancellationToken = default)
        {
            if (!User.IsDoctorFor(command.DoctorId))
            {
                return Forbid();
            }

            var result = await _mediator.Send(command, cancellationToken);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPut("UpdateSchedulesAsync")]
        public async Task<IActionResult> UpdateSchedulesAsync(Guid ScheduleId, UpsertScheduleCommand command, CancellationToken cancellationToken = default)
        {
            // The handler only looks up ScheduleId inside this doctor's own schedule list.
            if (!User.IsDoctorFor(command.DoctorId))
            {
                return Forbid();
            }

            command.SetScheduleId(ScheduleId);
            var result = await _mediator.Send(command, cancellationToken);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Roles = AppRoles.Doctor)]
        [HttpDelete("DeleteScheduleAsync")]
        public async Task<IActionResult> DeleteScheduleAsync(Guid ScheduleId, Guid DoctorId, CancellationToken cancellationToken = default)
        {
            if (!User.IsDoctorFor(DoctorId))
            {
                return Forbid();
            }

            await _mediator.Send(new DeleteScheduleCommand { ScheduleId = ScheduleId, DoctorId = DoctorId }, cancellationToken);
            return Ok("Deleted");
        }

        /// <summary>
        /// Sets what a 20 and a 40 minute visit cost. Visits already booked keep the fee they were booked at.
        /// </summary>
        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPut("FeesAsync")]
        public Task<IActionResult> SetFeesAsync(SetFeesCommand command, CancellationToken cancellationToken = default) =>
            ChangeOwnAvailabilityAsync(command.DoctorId, command, cancellationToken);

        /// <summary>
        /// Blocks part of a day, or all of it. Visits already booked in that time stay booked.
        /// </summary>
        [Authorize(Roles = AppRoles.Doctor)]
        [HttpPost("BlockedTimesAsync")]
        public Task<IActionResult> BlockTimeAsync([FromBody] BlockTimeCommand command, CancellationToken cancellationToken = default) =>
            ChangeOwnAvailabilityAsync(command.DoctorId, command, cancellationToken);

        [Authorize(Roles = AppRoles.Doctor)]
        [HttpDelete("BlockedTimesAsync")]
        public Task<IActionResult> UnblockTimeAsync(Guid DoctorId, Guid BlockedTimeId, CancellationToken cancellationToken = default) =>
            ChangeOwnAvailabilityAsync(DoctorId, new UnblockTimeCommand(DoctorId, BlockedTimeId), cancellationToken);

        private async Task<IActionResult> ChangeOwnAvailabilityAsync(Guid doctorId, IRequest<bool> command, CancellationToken cancellationToken)
        {
            if (!User.IsDoctorFor(doctorId))
            {
                return Forbid();
            }

            try
            {
                return await _mediator.Send(command, cancellationToken) ? Ok(true) : NotFound();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict("Your schedule changed while you were saving. Try again.");
            }
        }
    }
}
