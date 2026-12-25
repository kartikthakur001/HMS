using AuthenticationMicroservice.Entities;
using AuthenticationMicroservice.Repository;
using Common.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AuthorizationTests
{
	public class AccountPurgerTests
	{
		private readonly Mock<IAuth> _auth = new();
		private readonly Mock<ILinkedRecordAnonymizer> _anonymizer = new();

		private AccountPurger Purger() => new(_auth.Object, _anonymizer.Object, NullLogger<AccountPurger>.Instance);

		[Fact]
		public async Task Purge_AnonymizesTheLinkedRecord_ThenDeletesTheLogin()
		{
			var patientId = Guid.NewGuid();
			var user = DisabledUser(AppRoles.Patient, patientId: patientId);
			var now = DateTime.UtcNow;
			_auth.Setup(a => a.GetUsersDisabledBefore(now - TimeSpan.FromDays(10))).ReturnsAsync(new List<User> { user });

			var purged = await Purger().PurgeExpiredAsync(now, TimeSpan.FromDays(10), CancellationToken.None);

			Assert.Equal(1, purged);
			_anonymizer.Verify(a => a.AnonymizePatientAsync(patientId, It.IsAny<CancellationToken>()), Times.Once);
			_anonymizer.Verify(a => a.AnonymizeDoctorAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
			_auth.Verify(a => a.RemoveUser(user.Id), Times.Once);
		}

		[Fact]
		public async Task Purge_KeepsTheLoginWhenAnonymizingFails_AndCarriesOn()
		{
			var failing = DisabledUser(AppRoles.Doctor, doctorId: Guid.NewGuid());
			var fine = DisabledUser(AppRoles.Patient);
			_auth.Setup(a => a.GetUsersDisabledBefore(It.IsAny<DateTime>())).ReturnsAsync(new List<User> { failing, fine });
			_anonymizer.Setup(a => a.AnonymizeDoctorAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("store down"));

			var purged = await Purger().PurgeExpiredAsync(DateTime.UtcNow, TimeSpan.FromDays(10), CancellationToken.None);

			Assert.Equal(1, purged);
			_auth.Verify(a => a.RemoveUser(failing.Id), Times.Never);
			_auth.Verify(a => a.RemoveUser(fine.Id), Times.Once);
		}

		[Fact]
		public async Task Purge_RejectsANonPositiveGracePeriod()
		{
			await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Purger().PurgeExpiredAsync(DateTime.UtcNow, TimeSpan.Zero, CancellationToken.None));
		}

		private static User DisabledUser(string role, Guid? patientId = null, Guid? doctorId = null)
		{
			var user = new User("Someone", Guid.NewGuid() + "@test.com", AppRoles.Patient) { Id = Guid.NewGuid() };
			user.AssignRole(role, patientId, doctorId);
			user.Disable(DateTime.UtcNow.AddDays(-30));
			return user;
		}
	}
}
