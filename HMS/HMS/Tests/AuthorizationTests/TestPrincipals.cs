using System.Security.Claims;
using Common.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AuthorizationTests
{
	// Builds callers the way the Mono host does: claim names as issued, "role" as the role claim type.
	public static class TestPrincipals
	{
		public static ClaimsPrincipal Admin() => Build(AppRoles.Admin);

		public static ClaimsPrincipal Patient(Guid? patientId) => Build(AppRoles.Patient, patientId: patientId);

		public static ClaimsPrincipal Doctor(Guid? doctorId) => Build(AppRoles.Doctor, doctorId: doctorId);

		public static ClaimsPrincipal Build(string role, Guid? patientId = null, Guid? doctorId = null, Guid? impersonatorId = null)
		{
			var claims = new List<Claim>
			{
				new(AppClaims.UserId, Guid.NewGuid().ToString()),
				new(AppClaims.UserName, "Test " + role),
				new(AppClaims.Role, role),
			};
			if (patientId is Guid p) claims.Add(new Claim(AppClaims.PatientId, p.ToString()));
			if (doctorId is Guid d) claims.Add(new Claim(AppClaims.DoctorId, d.ToString()));
			if (impersonatorId is Guid i) claims.Add(new Claim(AppClaims.ImpersonatorId, i.ToString()));

			return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test", AppClaims.UserName, AppClaims.Role));
		}

		public static T As<T>(this T controller, ClaimsPrincipal user) where T : ControllerBase
		{
			controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } };
			return controller;
		}
	}
}
