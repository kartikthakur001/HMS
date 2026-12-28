using System.Text.Json.Serialization;
using MediatR;

namespace DoctorMicroservice.Commands
{
	/// <summary>Each returns false when there is no such doctor or blocked time.</summary>
	public sealed class SetFeesCommand : IRequest<bool>
	{
		[JsonRequired]
		public Guid DoctorId { get; init; }

		/// <summary>In rupees. Leave out to show no price for that length.</summary>
		public decimal? Fee20Minutes { get; init; }

		public decimal? Fee40Minutes { get; init; }
	}

	/// <summary>Leave both times out to block the whole day.</summary>
	public sealed class BlockTimeCommand : IRequest<bool>
	{
		[JsonRequired]
		public Guid DoctorId { get; init; }

		[JsonRequired]
		public DateOnly Date { get; init; }

		public TimeOnly? StartTime { get; init; }
		public TimeOnly? EndTime { get; init; }
	}

	public sealed record UnblockTimeCommand(Guid DoctorId, Guid BlockedTimeId) : IRequest<bool>;
}
