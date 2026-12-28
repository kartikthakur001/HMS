using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	public class AssignRoleCommandHandler : IRequestHandler<AssignRoleCommand, UserSummaryDto>
	{
		private readonly IAuth _auth;

		public AssignRoleCommandHandler(IAuth auth)
		{
			_auth = auth;
		}

		public async Task<UserSummaryDto> Handle(AssignRoleCommand request, CancellationToken cancellationToken)
		{
			var user = await _auth.AssignRole(request.ActingUserId, request.TargetUserId, request.Role, request.PatientId, request.DoctorId, cancellationToken);
			return UserSummaryDto.From(user);
		}
	}
}
