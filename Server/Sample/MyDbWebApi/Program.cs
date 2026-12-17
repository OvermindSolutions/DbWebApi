using Microsoft.AspNetCore.Authentication.Negotiate;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using DataBooster.DbWebApi;
using DataBooster.DbWebApi.DataAccess;
using MyDbWebApi;

var builder = WebApplication.CreateBuilder(args);
var settings = builder.Configuration.GetSection("MyDbWebApi").Get<MyDbWebApiSettings>() ?? new MyDbWebApiSettings();

// Connection string and DbWebApi settings come from appsettings.json (see the "ConnectionStrings" and "DataBooster.DbWebApi" sections).
ConfigHelper.Configure(builder.Configuration);

// Windows/Kerberos sign-in, as the IIS-hosted sample used. Swap in any ASP.NET Core authentication scheme.
if (settings.WindowsAuthentication)
	builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme).AddNegotiate();
builder.Services.AddAuthorization();

builder.Services.AddSingleton(settings);
builder.Services.AddSingleton<IDbWebApiAuthorization, MyDbWebApiAuthorization>();

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
	if (string.IsNullOrEmpty(settings.CorsOrigins) || settings.CorsOrigins == "*")
		policy.SetIsOriginAllowed(_ => true);
	else
		policy.WithOrigins(settings.CorsOrigins.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries));

	policy.AllowAnyHeader().AllowAnyMethod();

	// Lets cross-origin JavaScript read the file name of CSV and xlsx downloads.
	policy.WithExposedHeaders("Content-Disposition");

	if (settings.CorsSupportsCredentials)
		policy.AllowCredentials();
	if (settings.CorsPreflightMaxAge > 0)
		policy.SetPreflightMaxAge(System.TimeSpan.FromSeconds(settings.CorsPreflightMaxAge));
}));

builder.Services.AddControllers().AddDbWebApi();

// Accept JSON bodies sent as text/plain or application/octet-stream too, as the Web API 2 sample did.
builder.Services.Configure<MvcOptions>(options =>
{
	var json = options.InputFormatters.OfType<NewtonsoftJsonInputFormatter>().First();
	json.SupportedMediaTypes.Add("text/plain");
	json.SupportedMediaTypes.Add("application/octet-stream");
});

// DbWebApiOptions.DefaultPropertyNamingConvention = DbParallel.DataAccess.PropertyNamingConvention.PascalCase;

var app = builder.Build();

if (app.Environment.IsDevelopment())
	app.UseDeveloperExceptionPage();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
