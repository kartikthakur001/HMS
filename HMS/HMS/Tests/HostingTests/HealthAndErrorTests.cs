using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Common.Authorization;
using Common.Caching;
using Common.Hosting;
using FluentValidation;
using FluentValidation.Results;
using Hms.Hosting.Health;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HostingTests
{
	/// <summary>What the deploy check and a user see when something behind the API is broken.</summary>
	public sealed class HealthAndErrorTests
	{
		private const string Secret = "redis-7.internal:6379 password=hunter2";

		[Theory]
		[InlineData("/health/live", "")]
		[InlineData("/health/ready", "cosmos-db,redis")]
		[InlineData("/health/deploy", "cosmos-db,redis,cached-records")]
		public async Task Healthy_AnswersAnonymously_WithTheBuildAndEachCheck(string path, string checks)
		{
			using var app = new MonoApp();

			var response = await app.NewClient().GetAsync(path);
			var body = await response.Content.ReadFromJsonAsync<JsonElement>();

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			Assert.Equal("Healthy", body.GetProperty("status").GetString());
			Assert.Equal(HealthEndpoints.BuildCommit, body.GetProperty("version").GetString());
			Assert.Equal(checks, string.Join(',', body.GetProperty("checks").EnumerateObject().Select(check => check.Name)));
		}

		[Fact]
		public async Task RedisDown_FailsReadyAndDeploy_NotLive_AndLeaksNothing()
		{
			using var app = new MonoApp(services => services.AddSingleton<IDistributedCache, BrokenCache>());
			using var client = app.NewClient();

			foreach (var path in new[] { "/health/ready", "/health/deploy" })
			{
				var response = await client.GetAsync(path);
				var body = await response.Content.ReadAsStringAsync();
				Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
				Assert.Contains("\"redis\":\"Unhealthy\"", body);
				Assert.Contains("\"cosmos-db\":\"Healthy\"", body);
				Assert.DoesNotContain("hunter2", body);
			}
			Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
		}

		[Fact]
		public async Task ACachedRecordThatLosesItsData_FailsDeployOnly()
		{
			// Redis answers, but what comes back is an empty record.
			using var app = new MonoApp(services => services.AddScoped<ICacheService, ForgetfulCache>());
			using var client = app.NewClient();

			var deploy = await client.GetAsync("/health/deploy");

			Assert.Equal(HttpStatusCode.ServiceUnavailable, deploy.StatusCode);
			Assert.Contains("\"cached-records\":\"Unhealthy\"", await deploy.Content.ReadAsStringAsync());
			Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
		}

		[Fact]
		public async Task RepeatedCalls_ShareOneRunOfTheChecks()
		{
			var cache = new CountingCache();
			using var app = new MonoApp(services => services.AddSingleton<IDistributedCache>(cache));
			using var client = app.NewClient();

			await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => client.GetAsync("/health/ready")));

			Assert.Equal(1, cache.Reads);
		}

		[Fact]
		public async Task AnUnexpectedError_IsSafe_Traceable_AndReadableByTheBrowserApp()
		{
			var log = new RecordingLoggerProvider();
			using var app = new MonoApp(services =>
			{
				services.AddScoped<IDisabledRecordLookup>(_ => new ThrowingLookup(new InvalidOperationException(Secret)));
				services.AddSingleton<ILoggerProvider>(log);
			});
			var (patient, _) = await app.SignUpPatientAsync();
			patient.DefaultRequestHeaders.Add("Origin", MonoApp.FrontendOrigin);

			var response = await patient.GetAsync("/Doctors/GetAllDoctorsAsync");
			var body = await response.Content.ReadAsStringAsync();
			var id = JsonDocument.Parse(body).RootElement.GetProperty("correlationId").GetString()!;

			Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
			Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
			Assert.Matches("^[0-9a-f]{32}$", id);
			Assert.Equal(id, response.Headers.GetValues(CorrelationId.Header).Single());
			Assert.Contains(id, JsonDocument.Parse(body).RootElement.GetProperty("detail").GetString());
			Assert.DoesNotContain("hunter2", body);
			Assert.DoesNotContain("InvalidOperationException", body);
			// Without this header the browser hides the answer and the app can only say "Failed to fetch".
			Assert.Equal(MonoApp.FrontendOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
			Assert.Contains(log.Entries, entry =>
				entry.Level == LogLevel.Error && entry.Message.Contains(id) && entry.Exception?.Message == Secret);
		}

		[Fact]
		public async Task ARefusalFromAHandler_Is400_WithItsMessage()
		{
			using var app = new MonoApp(services => services.AddScoped<IDisabledRecordLookup>(_ =>
				new ThrowingLookup(new ValidationException([new ValidationFailure("Schedule", "The new schedule overlaps.")]))));
			var (patient, _) = await app.SignUpPatientAsync();

			var response = await patient.GetAsync("/Doctors/GetAllDoctorsAsync");
			var body = await response.Content.ReadFromJsonAsync<JsonElement>();

			Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
			Assert.Equal("The new schedule overlaps.", body.GetProperty("errors").GetProperty("Schedule")[0].GetString());
		}

		private sealed class ThrowingLookup(Exception error) : IDisabledRecordLookup
		{
			public Task<IReadOnlySet<Guid>> GetDisabledDoctorIdsAsync(CancellationToken cancellationToken = default) => throw error;
		}

		private sealed class ForgetfulCache : ICacheService
		{
			public Task SetCacheDataAsync<T>(string key, T value, CancellationToken cancellationToken = default) => Task.CompletedTask;
			public Task<T?> GetCacheDataAsync<T>(string key, CancellationToken cancellationToken = default) => Task.FromResult((T?)(object)"{}");
			public bool ClearCache(string service, Guid Id) => true;
		}

		private class BrokenCache : IDistributedCache
		{
			public virtual Task<byte[]?> GetAsync(string key, CancellationToken token = default) => throw new InvalidOperationException(Secret);
			public byte[]? Get(string key) => throw new InvalidOperationException(Secret);
			public void Refresh(string key) => throw new InvalidOperationException(Secret);
			public Task RefreshAsync(string key, CancellationToken token = default) => throw new InvalidOperationException(Secret);
			public void Remove(string key) => throw new InvalidOperationException(Secret);
			public Task RemoveAsync(string key, CancellationToken token = default) => throw new InvalidOperationException(Secret);
			public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw new InvalidOperationException(Secret);
			public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
				throw new InvalidOperationException(Secret);
		}

		private sealed class CountingCache : BrokenCache
		{
			private int _reads;
			public int Reads => _reads;

			public override Task<byte[]?> GetAsync(string key, CancellationToken token = default)
			{
				Interlocked.Increment(ref _reads);
				return Task.FromResult<byte[]?>(null);
			}
		}

		private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
		{
			public System.Collections.Concurrent.ConcurrentBag<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];
			public ILogger CreateLogger(string categoryName) => this;
			public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
			public bool IsEnabled(LogLevel logLevel) => true;
			public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
				Entries.Add((logLevel, formatter(state, exception), exception));
			public void Dispose()
			{
				// Nothing to release.
			}
		}
	}
}
