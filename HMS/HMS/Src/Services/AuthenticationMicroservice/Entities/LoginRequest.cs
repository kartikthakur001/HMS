using FluentValidation;

namespace AuthenticationMicroservice.Entities
{
	public class LoginRequest
	{
			public string Email { get; set; } = string.Empty;
			public string password { get; set; } = string.Empty;
	
	       public LoginRequest(string Email,string password)
		   {
			   this.Email=Email;
			   this.password = password;
		   }
		
	}
}

