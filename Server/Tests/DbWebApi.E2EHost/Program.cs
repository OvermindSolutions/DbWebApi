using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Threading;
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

namespace DbWebApi.E2EHost
{
	// Usage: DBWEBAPI_TEST_SQLSERVER="<connection string to master>" dotnet run -- [port]
	// Creates the DbWebApiTest database, then serves the sample on http://localhost:<port>/ (default 5089) until stopped.
	internal static class HostMain
	{
		// Not named Program: WebApplicationFactory<Program> below must find the sample's Program class.
		public static async Task<int> Main(string[] args)
		{
			string masterConnectionString = Environment.GetEnvironmentVariable("DBWEBAPI_TEST_SQLSERVER");
			if (string.IsNullOrWhiteSpace(masterConnectionString))
			{
				Console.Error.WriteLine("Set DBWEBAPI_TEST_SQLSERVER to a SQL Server connection string where the DbWebApiTest database may be created.");
				return 2;
			}
			int port = args.Length > 0 ? int.Parse(args[0]) : 5089;

			string script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "TestDatabase.sql"));
			using (var connection = new SqlConnection(masterConnectionString))
			{
				await connection.OpenAsync();
				foreach (string batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline).Where(b => !string.IsNullOrWhiteSpace(b)))
					using (var command = new SqlCommand(batch, connection))
						await command.ExecuteNonQueryAsync();
			}

			Environment.SetEnvironmentVariable("MyDbWebApi__WindowsAuthentication", "false");
			// The sample's appsettings.json is copied next to this program; use it as the content root wherever this runs from.
			Environment.SetEnvironmentVariable("ASPNETCORE_TEST_CONTENTROOT_MYDBWEBAPI", AppContext.BaseDirectory);

			using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
			{
				builder.UseEnvironment("Development");
				builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
				builder.ConfigureTestServices(services =>
				{
					services.AddAuthentication(E2EAuthHandler.SchemeName)
						.AddScheme<AuthenticationSchemeOptions, E2EAuthHandler>(E2EAuthHandler.SchemeName, _ => { });
					services.PostConfigure<AuthenticationOptions>(o =>
					{
						o.DefaultScheme = E2EAuthHandler.SchemeName;
						o.DefaultAuthenticateScheme = E2EAuthHandler.SchemeName;
						o.DefaultChallengeScheme = E2EAuthHandler.SchemeName;
					});
				});
			});
			factory.UseKestrel(kestrel => kestrel.ListenLocalhost(port));
			factory.StartServer();

			ConfigHelper.ConnectionString = new SqlConnectionStringBuilder(masterConnectionString) { InitialCatalog = "DbWebApiTest" }.ConnectionString;
			ConfigHelper.DbProviderFactory = SqlClientFactory.Instance;

			Console.WriteLine($"DbWebApi end-to-end host listening on http://localhost:{port}/");

			using var stop = new CancellationTokenSource();
			Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
			AppDomain.CurrentDomain.ProcessExit += (_, _) => stop.Cancel();
			try { await Task.Delay(Timeout.Infinite, stop.Token); } catch (OperationCanceledException) { }
			return 0;
		}
	}

	/// <summary>Signs every request in as a fixed test user.</summary>
	internal sealed class E2EAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
	{
		public const string SchemeName = "E2E";

		public E2EAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
			: base(options, logger, encoder) { }

		protected override Task<AuthenticateResult> HandleAuthenticateAsync()
		{
			var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, @"TEST\dbwebapi-e2e") }, SchemeName);
			return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
		}
	}
}
