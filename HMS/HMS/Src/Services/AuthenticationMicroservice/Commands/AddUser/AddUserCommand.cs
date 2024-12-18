using System.Text.Json.Serialization;
using AuthenticationMicroservice.Entities;
using MediatR;

namespace AuthenticationMicroservice.Commands
{

public class AddUserCommand() : IRequest<User>
{

	    [JsonIgnore]
	    public Guid Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Email { get; set; } = string.Empty;
		public string Password { get; set; } = string.Empty;
    }   
}
