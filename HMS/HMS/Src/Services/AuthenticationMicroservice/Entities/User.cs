namespace AuthenticationMicroservice.Entities
{
	public class User
	{
		public Guid Id { get; set; }
		public string Name { get; set; } 
		public string Email { get; set; } 
		public string Password { get; set; }

		public User(Guid Id,string Name,string Email,string Password)
		{
			this.Id = Id;
			this.Name  = Name;
			this.Email = Email;
			this.Password = Password;	
		}
	}
}
