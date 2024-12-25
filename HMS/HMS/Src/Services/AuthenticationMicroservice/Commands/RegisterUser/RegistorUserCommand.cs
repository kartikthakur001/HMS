using System.Text.Json.Serialization;
using AuthenticationMicroservice.Entities;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
    // Command to register a new user
    public class RegistorUserCommand : IRequest<int>
    {
        // Name of the user
        public string Name { get; set; } = string.Empty;

        // Email of the user
        public string Email { get; set; } = string.Empty;

        // Password of the user
        public string Password { get; set; } = string.Empty;
    }
}
