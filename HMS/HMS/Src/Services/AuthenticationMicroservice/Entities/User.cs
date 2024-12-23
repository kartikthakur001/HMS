namespace AuthenticationMicroservice.Entities
{
    // Represents a user entity
    public class User
    {
        // Unique identifier for the user
        public Guid Id { get; set; }

        // Name of the user
        public string Name { get; set; }

        // Email of the user
        public string Email { get; set; }

        // Password of the user
        public string Password { get; set; }

        // Constructor to initialize the user with Id, Name, Email, and Password
        public User(Guid Id, string Name, string Email, string Password)
        {
            this.Id = Id;
            this.Name = Name;
            this.Email = Email;
            this.Password = Password;
        }
    }
}
