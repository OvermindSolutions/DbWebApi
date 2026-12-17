using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DataBooster.DbWebApi.DataAccess;
using Xunit;

namespace DataBooster.DbWebApi.Tests
{
	/// <summary>
	/// Starts the sample server in memory against a real SQL Server.
	/// Set DBWEBAPI_TEST_SQLSERVER to a connection string for a server where the tests may create the DbWebApiTest database;
	/// the tests are skipped when it is not set. See Server/Tests/README.md.
	/// </summary>
	public sealed class SqlServerFixture : IAsyncLifetime
	{
		public const string ConnectionStringVariable = "DBWEBAPI_TEST_SQLSERVER";

		private WebApplicationFactory<Program> _Factory;

		public bool IsAvailable { get; private set; }
		public HttpClient Client { get; private set; }

		public async ValueTask InitializeAsync()
		{
			string masterConnectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);

			if (string.IsNullOrWhiteSpace(masterConnectionString))
				return;

			await CreateTestDatabaseAsync(masterConnectionString);

			// Negotiate needs a real Kestrel connection; the in-memory test server signs in with TestAuthHandler instead.
			Environment.SetEnvironmentVariable("MyDbWebApi__WindowsAuthentication", "false");

			_Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
			{
				builder.UseEnvironment("Development");
				builder.ConfigureLogging(logging => logging.ClearProviders());
				builder.ConfigureTestServices(services =>
				{
					services.AddAuthentication(TestAuthHandler.SchemeName)
						.AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
					services.PostConfigure<AuthenticationOptions>(o =>
					{
						o.DefaultScheme = TestAuthHandler.SchemeName;
						o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
						o.DefaultChallengeScheme = TestAuthHandler.SchemeName;
					});
				});
			});

			Client = _Factory.CreateClient();

			// The sample's appsettings.json names a placeholder server; point DbWebApi at the test database instead.
			ConfigHelper.ConnectionString = new SqlConnectionStringBuilder(masterConnectionString) { InitialCatalog = "DbWebApiTest" }.ConnectionString;
			ConfigHelper.DbProviderFactory = SqlClientFactory.Instance;
			IsAvailable = true;
		}

		private static async Task CreateTestDatabaseAsync(string masterConnectionString)
		{
			string script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "TestDatabase.sql"));
			var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline).Where(b => !string.IsNullOrWhiteSpace(b));

			using (var connection = new SqlConnection(masterConnectionString))
			{
				await connection.OpenAsync();

				foreach (string batch in batches)
					using (var command = new SqlCommand(batch, connection))
						await command.ExecuteNonQueryAsync();
			}
		}

		public async ValueTask DisposeAsync()
		{
			Client?.Dispose();

			if (_Factory != null)
				await _Factory.DisposeAsync();
		}

		public void SkipIfUnavailable()
		{
			Assert.SkipUnless(IsAvailable, $"Set {ConnectionStringVariable} to run the SQL Server integration tests.");
		}
	}

	internal sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
	{
		public const string SchemeName = "Test";
		public const string UserName = @"TEST\dbwebapi";

		public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
			: base(options, logger, encoder) { }

		protected override Task<AuthenticateResult> HandleAuthenticateAsync()
		{
			var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, UserName) }, SchemeName);
			return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
		}
	}

	[CollectionDefinition(Name)]
	public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
	{
		public const string Name = "SQL Server";
	}
}
