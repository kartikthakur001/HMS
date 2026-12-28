using AuthenticationMicroservice.Entities;
using MediatR;

namespace AuthenticationMicroservice.Queries
{
	public record GetUsersQuery : IRequest<List<UserSummaryDto>>;

	public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, List<UserSummaryDto>>
	{
		private readonly Repository.IAuth _auth;

		public GetUsersQueryHandler(Repository.IAuth auth)
		{
			_auth = auth;
		}

		public async Task<List<UserSummaryDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
		{
			var users = await _auth.GetUsers(cancellationToken);
			return users.Select(UserSummaryDto.From).ToList();
		}
	}
}
