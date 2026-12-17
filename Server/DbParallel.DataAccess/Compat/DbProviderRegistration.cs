// On .NET Framework, ADO.NET providers were registered in machine.config, so
// DbProviderFactories.GetFactory("System.Data.SqlClient") just worked. Modern .NET has no such
// registry, so register the providers this assembly is built against when it loads.
// Existing config files that name "System.Data.SqlClient" keep working with Microsoft.Data.SqlClient.

using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.Data.SqlClient;

namespace DbParallel.DataAccess
{
	public static class DbProviderRegistration
	{
		/// <summary>
		/// Makes sure the providers are registered with <see cref="DbProviderFactories"/>. Safe to call more than once.
		/// </summary>
		public static void EnsureRegistered()
		{
			RegisterProviders();
		}

#pragma warning disable CA2255 // Intentional: providers must be registered before any DbProviderFactories lookup.
		[ModuleInitializer]
#pragma warning restore CA2255
		internal static void RegisterProviders()
		{
			DbProviderFactories.RegisterFactory("Microsoft.Data.SqlClient", SqlClientFactory.Instance);
			DbProviderFactories.RegisterFactory("System.Data.SqlClient", SqlClientFactory.Instance);
#if ORACLE
			DbProviderFactories.RegisterFactory("Oracle.ManagedDataAccess.Client", Oracle.ManagedDataAccess.Client.OracleClientFactory.Instance);
			DbProviderFactories.RegisterFactory("Oracle.DataAccess.Client", Oracle.ManagedDataAccess.Client.OracleClientFactory.Instance);
#endif
		}
	}
}
