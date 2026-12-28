using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Common.Security;

namespace AuthorizationTests
{
	/// <summary>A throwaway JWT key, new on every run, set before any test starts.</summary>
	internal static class TestSigningKey
	{
		[ModuleInitializer]
		internal static void Set() => Environment.SetEnvironmentVariable(
			JwtSigningKey.EnvironmentVariable, Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
	}
}
