namespace MyDbWebApi
{
	/// <summary>Sample settings, bound from the "MyDbWebApi" section of appsettings.json.</summary>
	public class MyDbWebApiSettings
	{
		/// <summary>Sign users in with Windows/Kerberos (Negotiate). Turn off to plug in another scheme.</summary>
		public bool WindowsAuthentication { get; set; } = true;
		/// <summary>Comma-separated allowed origins, or "*" for any origin.</summary>
		public string CorsOrigins { get; set; } = "*";
		public bool CorsSupportsCredentials { get; set; } = true;
		/// <summary>Seconds a browser may cache a CORS preflight response.</summary>
		public long CorsPreflightMaxAge { get; set; } = 3600;
		/// <summary>If set, the signed-in user name is passed to every stored procedure as this parameter.</summary>
		public string UserNameReservedParameter { get; set; } = string.Empty;
	}
}
