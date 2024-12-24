using DoctorMicroservice.Commands;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoctorMicroservice.Controllers
{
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
        [HttpPut("UpdateDoctorAsync")]
        public async Task<IActionResult> UpdateDoctorAsync(Guid id, UpsertDoctorCommand command)
        {
            command.SetDoctorId(id);
            var result = await _mediator.Send(command);
            return result == null ? NotFound() : Ok(result);
        }

        /// <summary>
        /// Delete an existing doctor.
        /// </summary>
        /// <param name="id">doctor id</param>
        [HttpDelete("{id}/DeleteDoctorAsync")]
        public async Task<IActionResult> DeleteDoctorAsync(Guid id)
        {
            await _mediator.Send(new DeleteDoctorCommand { DoctorId = id });
            return Ok("Deleted");
        }

        [HttpPost("AddSchedulesAsync")]
        public async Task<IActionResult> AddSchedulesAsync([FromBody] UpsertScheduleCommand command)
        {
            var result = await _mediator.Send(command);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPut("UpdateSchedulesAsync")]
        public async Task<IActionResult> UpdateSchedulesAsync(Guid ScheduleId, UpsertScheduleCommand command)
        {
            command.SetScheduleId(ScheduleId);
            var result = await _mediator.Send(command);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpDelete("DeleteScheduleAsync")]
        public async Task<IActionResult> DeleteScheduleAsync(Guid ScheduleId, Guid DoctorId)
        {
            await _mediator.Send(new DeleteScheduleCommand { ScheduleId = ScheduleId, DoctorId = DoctorId });
            return Ok("Deleted");
        }
    }
}
