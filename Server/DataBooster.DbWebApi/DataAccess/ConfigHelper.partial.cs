// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.Data.Common;
using System.Configuration;
using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;
using Microsoft.Extensions.Configuration;

namespace DataBooster.DbWebApi.DataAccess
{
	public static partial class ConfigHelper
	{
		const string _DefaultDetectDdlChangesProcSettingKey = "DataBooster.DbWebApi.DetectDdlChangesProc";

		private static string _DetectDdlChangesProcSettingKey = _DefaultDetectDdlChangesProcSettingKey;
		public static string DetectDdlChangesProcSettingKey
		{
			get
			{
				return _DetectDdlChangesProcSettingKey;
			}
			set
			{
				string newSettingKey = string.IsNullOrEmpty(value) ? _DefaultDetectDdlChangesProcSettingKey : value;

				if (newSettingKey != _DetectDdlChangesProcSettingKey)
				{
					_DetectDdlChangesProcSettingKey = newSettingKey;
					_DetectDdlChangesProc = ReadDetectDdlChangesProcSetting();
				}
			}
		}

		private static string ReadDetectDdlChangesProcSetting()
		{
			return System.Configuration.ConfigurationManager.AppSettings[_DetectDdlChangesProcSettingKey] ?? string.Empty;
		}

		private static string _DetectDdlChangesProc;
		public static string DetectDdlChangesProc
		{
			get
			{
				if (_DetectDdlChangesProc == null)
					_DetectDdlChangesProc = ReadDetectDdlChangesProcSetting();

				return _DetectDdlChangesProc;
			}
			set
			{
				_DetectDdlChangesProc = value;
			}
		}


		public static string ConnectionSettingKey
		{
			get
			{
				return _ConnectionSettingKey;
			}
			set
			{
				if (string.IsNullOrWhiteSpace(value))
					throw new ArgumentNullException("ConnectionSettingKey");

				_ConnectionSettingKey = value;

				ConnectionStringSettings connSetting = System.Configuration.ConfigurationManager.ConnectionStrings[_ConnectionSettingKey];
				_DbProviderFactory = DbProviderFactories.GetFactory(connSetting.ProviderName);
				_ConnectionString = connSetting.ConnectionString;
			}
		}

		/// <summary>
		/// The ADO.NET provider used when no provider name is configured.
		/// </summary>
		public static DbProviderFactory DefaultDbProviderFactory
		{
			get
			{
#if ORACLE
				return Oracle.ManagedDataAccess.Client.OracleClientFactory.Instance;
#else
				return Microsoft.Data.SqlClient.SqlClientFactory.Instance;
#endif
			}
		}

		static partial void OnInitialized()
		{
			if (_DbProviderFactory == null)
				_DbProviderFactory = DefaultDbProviderFactory;
		}

		/// <summary>
		/// Reads DbWebApi settings from ASP.NET Core configuration (appsettings.json, environment variables, ...).
		/// <para>ConnectionStrings:DataBooster.DbWebApi.MainConnection - the database connection string (required);</para>
		/// <para>DataBooster.DbWebApi:ProviderName - optional ADO.NET provider invariant name, e.g. "Microsoft.Data.SqlClient";</para>
		/// <para>DataBooster.DbWebApi:MainPackage - optional prefix put before every stored procedure name;</para>
		/// <para>DataBooster.DbWebApi:DetectDdlChangesProc - optional stored procedure that reports altered procedures.</para>
		/// </summary>
		public static void Configure(IConfiguration configuration)
		{
			if (configuration == null)
				throw new ArgumentNullException(nameof(configuration));

			string connectionString = configuration.GetConnectionString(_ConnectionSettingKey);
			if (!string.IsNullOrWhiteSpace(connectionString))
				ConnectionString = connectionString;

			string providerName = configuration["DataBooster.DbWebApi:ProviderName"];
			if (!string.IsNullOrWhiteSpace(providerName))
			{
				DbParallel.DataAccess.DbProviderRegistration.EnsureRegistered();
				DbProviderFactory = DbProviderFactories.GetFactory(providerName);
			}

			string package = configuration["DataBooster.DbWebApi:MainPackage"];
			if (package != null)
				DatabasePackage = package;

			string detectDdlChangesProc = configuration["DataBooster.DbWebApi:DetectDdlChangesProc"];
			if (detectDdlChangesProc != null)
				DetectDdlChangesProc = detectDdlChangesProc;
		}
	}
}
