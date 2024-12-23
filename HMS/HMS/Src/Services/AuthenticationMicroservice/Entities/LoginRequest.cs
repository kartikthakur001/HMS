namespace AuthenticationMicroservice.Entities
{
    // Represents a login request
    public class LoginRequest
    {
        // Email of the user
        public string Email { get; set; }

        // Password of the user
        public string Password { get; set; }

        // Constructor to initialize the login request with email and password
        public LoginRequest(string Email, string Password)
        {
            this.Email = Email;
            this.Password = Password;
        }
    }
}
