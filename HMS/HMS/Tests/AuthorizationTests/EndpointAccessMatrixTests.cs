using System.Reflection;
using AppointmentMicroservice.Controllers;
using AuthenticationMicroservice.Controllers;
using Common.Authorization;
using DoctorMicroservice.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientMicroservice.Controllers;

namespace AuthorizationTests
{
	/// <summary>
	/// The permissions matrix, written out once. Fails if any endpoint's role or policy attribute drifts,
	/// or if a new endpoint is added without being listed here.
	/// </summary>
	public class EndpointAccessMatrixTests
	{
		private const string Anonymous = "anonymous";

		public static readonly TheoryData<Type, string, string> Matrix = new()
		{
			{ typeof(AuthController), nameof(AuthController.ValidateUserAsync), Anonymous },
			{ typeof(AuthController), nameof(AuthController.RegistorUserAsync), Anonymous },
			{ typeof(AuthController), nameof(AuthController.SignUpPatientAsync), Anonymous },
			{ typeof(AuthController), nameof(AuthController.GetUsersAsync), Roles(AppRoles.Admin) },
			{ typeof(AuthController), nameof(AuthController.InviteDoctorAsync), Policy(AppPolicies.ManageDirectory) },
			{ typeof(AuthController), nameof(AuthController.ResendInviteAsync), Policy(AppPolicies.ManageDirectory) },
			{ typeof(AuthController), nameof(AuthController.SetPasswordAsync), Anonymous },
			{ typeof(AuthController), nameof(AuthController.ForgotPasswordAsync), Anonymous },
			{ typeof(AuthController), nameof(AuthController.ResetPasswordAsync), Anonymous },
			{ typeof(AuthController), nameof(AuthController.ChangePasswordAsync), Roles(AppRoles.PatientOrDoctor) },
			{ typeof(AuthController), nameof(AuthController.GetActivityAsync), Roles(AppRoles.Admin) },
			{ typeof(AuthController), nameof(AuthController.AssignRoleAsync), Policy(AppPolicies.ManageDirectory) },
			{ typeof(AuthController), nameof(AuthController.ImpersonateAsync), Policy(AppPolicies.Impersonate) },
			{ typeof(AuthController), nameof(AuthController.DisableAsync), Policy(AppPolicies.DisableAccounts) },
			{ typeof(AuthController), nameof(AuthController.EnableAsync), Policy(AppPolicies.DisableAccounts) },
			{ typeof(AuthController), nameof(AuthController.RemoveUserAsync), Policy(AppPolicies.HardDelete) },

			{ typeof(AppointmentController), nameof(AppointmentController.FixAppointmentAsync), Roles(AppRoles.Patient) },
			{ typeof(AppointmentController), nameof(AppointmentController.GetAllAppointmentsAsync), Roles(AppRoles.All) },
			{ typeof(AppointmentController), nameof(AppointmentController.GetAppointmentByIdAsync), Roles(AppRoles.All) },
			{ typeof(AppointmentController), nameof(AppointmentController.UpdateAppointmentAsync), Roles(AppRoles.Doctor) },
			{ typeof(AppointmentController), nameof(AppointmentController.DeleteAppointmentAsync), Roles(AppRoles.PatientOrDoctor) },
			{ typeof(AppointmentController), nameof(AppointmentController.SlotsAsync), Roles(AppRoles.Patient) },
			{ typeof(AppointmentController), nameof(AppointmentController.CancelAppointmentAsync), Roles(AppRoles.PatientOrDoctor) },

			{ typeof(PatientController), nameof(PatientController.RegisterPatientAsync), Roles(AppRoles.Patient) },
			{ typeof(PatientController), nameof(PatientController.GetAllPatientsDataAsync), Roles(AppRoles.AdminOrDoctor) },
			{ typeof(PatientController), nameof(PatientController.GetPatientDataByIdAsync), Roles(AppRoles.All) },
			{ typeof(PatientController), nameof(PatientController.UpdatePatientRegistrationAsync), Roles(AppRoles.Patient) },
			{ typeof(PatientController), nameof(PatientController.RemovePatientRegistrationAsync), Policy(AppPolicies.HardDelete) },
			{ typeof(PatientController), nameof(PatientController.AddMedicalRecordAsync), Roles(AppRoles.Doctor) },
			{ typeof(PatientController), nameof(PatientController.AddPrescriptionAsync), Roles(AppRoles.Doctor) },

			{ typeof(DoctorController), nameof(DoctorController.CreateDoctorRecordAsync), Policy(AppPolicies.ManageDirectory) },
			{ typeof(DoctorController), nameof(DoctorController.SetHospitalLocationAsync), Policy(AppPolicies.ManageDirectory) },
			{ typeof(DoctorController), nameof(DoctorController.GetAllDoctorsAsync), Roles(AppRoles.All) },
			{ typeof(DoctorController), nameof(DoctorController.GetDoctorByIdAsync), Roles(AppRoles.All) },
			{ typeof(DoctorController), nameof(DoctorController.UpdateDoctorAsync), Roles(AppRoles.Doctor) },
			{ typeof(DoctorController), nameof(DoctorController.DeleteDoctorAsync), Policy(AppPolicies.HardDelete) },
			{ typeof(DoctorController), nameof(DoctorController.AddSchedulesAsync), Roles(AppRoles.Doctor) },
			{ typeof(DoctorController), nameof(DoctorController.UpdateSchedulesAsync), Roles(AppRoles.Doctor) },
			{ typeof(DoctorController), nameof(DoctorController.DeleteScheduleAsync), Roles(AppRoles.Doctor) },
			{ typeof(DoctorController), nameof(DoctorController.SetFeesAsync), Roles(AppRoles.Doctor) },
			{ typeof(DoctorController), nameof(DoctorController.BlockTimeAsync), Roles(AppRoles.Doctor) },
			{ typeof(DoctorController), nameof(DoctorController.UnblockTimeAsync), Roles(AppRoles.Doctor) },
		};

		[Theory]
		[MemberData(nameof(Matrix))]
		public void Endpoint_HasTheExpectedAccessRule(Type controller, string action, string expected)
		{
			Assert.Equal(expected, Describe(controller.GetMethod(action)!));
		}

		[Fact]
		public void EveryEndpoint_IsListedInTheMatrix()
		{
			var listed = Matrix.Select(row => ((Type)row[0], (string)row[1])).ToHashSet();
			var controllers = new[] { typeof(AuthController), typeof(AppointmentController), typeof(PatientController), typeof(DoctorController) };

			var endpoints = controllers.SelectMany(c => c
				.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
				.Where(m => m.GetCustomAttributes().Any(a => a is Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute))
				.Select(m => (c, m.Name)));

			Assert.All(endpoints, e => Assert.True(listed.Contains(e), $"{e.c.Name}.{e.Name} is not in the matrix"));
		}

		[Fact]
		public void AdminHasNoClinicalWrites()
		{
			// Admin's writes are limited to the directory policies; no role-based write endpoint lists Admin.
			var clinicalWrites = new[]
			{
				(typeof(AppointmentController), nameof(AppointmentController.FixAppointmentAsync)),
				(typeof(AppointmentController), nameof(AppointmentController.UpdateAppointmentAsync)),
				(typeof(AppointmentController), nameof(AppointmentController.DeleteAppointmentAsync)),
				(typeof(AppointmentController), nameof(AppointmentController.CancelAppointmentAsync)),
				(typeof(PatientController), nameof(PatientController.RegisterPatientAsync)),
				(typeof(PatientController), nameof(PatientController.UpdatePatientRegistrationAsync)),
				(typeof(PatientController), nameof(PatientController.AddMedicalRecordAsync)),
				(typeof(PatientController), nameof(PatientController.AddPrescriptionAsync)),
				(typeof(DoctorController), nameof(DoctorController.UpdateDoctorAsync)),
				(typeof(DoctorController), nameof(DoctorController.AddSchedulesAsync)),
				(typeof(DoctorController), nameof(DoctorController.UpdateSchedulesAsync)),
				(typeof(DoctorController), nameof(DoctorController.DeleteScheduleAsync)),
				(typeof(DoctorController), nameof(DoctorController.SetFeesAsync)),
				(typeof(DoctorController), nameof(DoctorController.BlockTimeAsync)),
				(typeof(DoctorController), nameof(DoctorController.UnblockTimeAsync)),
			};

			Assert.All(clinicalWrites, e => Assert.DoesNotContain(AppRoles.Admin, Describe(e.Item1.GetMethod(e.Item2)!)));
		}

		private static string Roles(string roles) => "roles:" + roles;

		private static string Policy(string policy) => "policy:" + policy;

		private static string Describe(MethodInfo method)
		{
			if (method.GetCustomAttribute<AllowAnonymousAttribute>() is not null)
			{
				return Anonymous;
			}

			var rule = method.GetCustomAttributes<AuthorizeAttribute>().SingleOrDefault();
			if (rule is null)
			{
				return "missing";
			}

			return rule.Policy is not null ? Policy(rule.Policy) : Roles(rule.Roles ?? "");
		}
	}
}
