using FluentValidation;

namespace AuthenticationMicroservice.Entities
{
	public class LoginRequest
	{
			public string Email { get; set; }
			public string password { get; set; }
	
	       public LoginRequest(string Email,string password)
		   {
			   this.Email=Email;
			   this.password = password;
		   }
		
	}
}

