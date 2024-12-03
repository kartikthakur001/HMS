namespace AuthenticationMicroservice.Entities
{
	public class User
	{
		public Guid Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Email { get; set; } = string.Empty;
		public string Password { get; set; } = string.Empty;

		public User(Guid Id,string Name,string Email,string Password)
		{
			this.Id = Id;
			this.Name  = Name;
			this.Email = Email;
			this.Password = Password;	
		}
	}
}
