using AutoMapper;
using Common.Enums;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using Moq;

namespace DoctorMicroserviceTests.Commands
{
    public class UpsertScheduleTests
    {
        private static readonly DateOnly Day = new(2030, 1, 15);

        private static Schedule Slot(int startHour, int startMinute, int endHour, int endMinute) =>
            new(Day, new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute), true) { ScheduleID = Guid.NewGuid() };

        private static UpsertScheduleCommandHandler HandlerFor(params Schedule[] slots)
        {
            var doctor = new Doctor("Dr. Rao", Specialization.Cardiology, "PMC-1", "987-654-3210", "City Care");
            doctor.Schedules.AddRange(slots);
            var repository = new Mock<IDoctorRepository>();
            repository.Setup(r => r.GetByDoctorIdAsync(It.IsAny<Guid>())).ReturnsAsync(doctor);
            return new UpsertScheduleCommandHandler(Mock.Of<IMapper>(), repository.Object);
        }

        private static UpsertScheduleCommand Move(Schedule slot, TimeOnly start, TimeOnly end)
        {
            var command = new UpsertScheduleCommand { DoctorId = Guid.NewGuid(), Date = Day, StartTime = start, EndTime = end, IsAvailable = true };
            command.SetScheduleId(slot.ScheduleID);
            return command;
        }

        [Fact]
        public async Task A_slot_can_move_to_a_time_that_overlaps_its_old_one()
        {
            var slot = Slot(10, 0, 10, 30);

            await HandlerFor(slot).Handle(Move(slot, new TimeOnly(10, 15), new TimeOnly(10, 45)), CancellationToken.None);

            Assert.Equal(new TimeOnly(10, 15), slot.StartTime);
        }

        [Fact]
        public async Task A_slot_cannot_move_onto_another_slot()
        {
            var slot = Slot(10, 0, 10, 30);
            var other = Slot(11, 0, 11, 30);

            await Assert.ThrowsAnyAsync<Exception>(() =>
                HandlerFor(slot, other).Handle(Move(slot, new TimeOnly(11, 15), new TimeOnly(11, 45)), CancellationToken.None));

            Assert.Equal(new TimeOnly(10, 0), slot.StartTime);
        }

        [Fact]
        public void A_slot_must_end_after_it_starts()
        {
            var command = new UpsertScheduleCommand { DoctorId = Guid.NewGuid(), Date = Day, StartTime = new TimeOnly(11, 0), EndTime = new TimeOnly(10, 0) };

            var result = new UpsertScheduleCommandValidator().Validate(command);

            Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpsertScheduleCommand.EndTime));
        }
    }
}
