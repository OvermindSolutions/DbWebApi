// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.Linq;
using System.Buffers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Serialization;
using DataBooster.DbWebApi.Csv;
using DataBooster.DbWebApi.Excel;
using DataBooster.DbWebApi.Formatters;

namespace DataBooster.DbWebApi
{
	/// <summary>
	/// Choose which response and request formats DbWebApi adds to MVC.
	/// </summary>
	public class DbWebApiFormatOptions
	{
		public bool SupportRazor { get; set; } = true;
		public bool SupportJsonp { get; set; } = true;
		public bool SupportXlsx { get; set; } = true;
		public bool SupportCsv { get; set; } = true;
		public bool SupportBson { get; set; } = true;
		public bool SupportXml { get; set; } = true;
		public bool SupportFormUrlEncoded { get; set; } = true;
		public bool SupportMultipartForm { get; set; } = true;
	}

	public static partial class WebApiExtensions
	{
		#region Registration

		/// <summary>
		/// Registers DbWebApi with ASP.NET Core MVC: Newtonsoft.Json (as DbWebApi 1.x used), XML, BSON, JSONP,
		/// Razor templating, CSV, xlsx, and form/multipart input binding for <see cref="InputParameters"/>.
		/// Replaces <c>HttpConfiguration.RegisterDbWebApi()</c> from the ASP.NET Web API 2 version.
		/// </summary>
		public static IMvcBuilder AddDbWebApi(this IMvcBuilder mvcBuilder, Action<DbWebApiFormatOptions> configure = null)
		{
			if (mvcBuilder == null)
				throw new ArgumentNullException(nameof(mvcBuilder));

			var formatOptions = new DbWebApiFormatOptions();
			configure?.Invoke(formatOptions);

			DbWebApiOptions.DerivedParametersCacheExpireInterval = TimeSpan.FromDays(1);

			// Keep DbWebApi 1.x JSON: property names and result-set column names exactly as the database returns them
			// (ASP.NET Core would otherwise camel-case them). Use ?NamingCase=CamelCase to ask for camel case per request.
			mvcBuilder.AddNewtonsoftJson(o => o.SerializerSettings.ContractResolver = new DefaultContractResolver());

			if (formatOptions.SupportXml)
				mvcBuilder.AddXmlDataContractSerializerFormatters();

			MapFormat("json", MediaTypeConstants.ApplicationJson);

			if (formatOptions.SupportXml)
				MapFormat("xml", MediaTypeConstants.ApplicationXml);
			if (formatOptions.SupportBson)
				MapFormat("bson", MediaTypeConstants.ApplicationBson);
			if (formatOptions.SupportJsonp)
			{
				MapFormat("jsonp", MediaTypeConstants.ApplicationJavascript);
				_JsonpEnabled = true;
			}
			if (formatOptions.SupportRazor)
			{
				MapFormat("razor", MediaTypeConstants.TextRazor);
				_RazorMediaTypes.Add(MediaTypeConstants.TextRazor);
				_RazorMediaTypes.Add(MediaTypeConstants.ApplicationRazor);
			}
			if (formatOptions.SupportCsv)
				AddFormatPlug(new CsvFormatPlug());
			if (formatOptions.SupportXlsx)
				AddFormatPlug(new XlsxFormatPlug());

			mvcBuilder.Services.AddOptions<MvcOptions>().Configure<IOptions<MvcNewtonsoftJsonOptions>>((options, jsonOptions) =>
			{
				options.RespectBrowserAcceptHeader = true;		// ASP.NET Web API honoured Accept from browsers; MVC ignores it by default.

				foreach (var mapping in _FormatMappings)
					options.FormatterMappings.SetMediaTypeMappingForFormat(mapping.Key, mapping.Value);

				var serializerSettings = jsonOptions.Value.SerializerSettings;

				if (formatOptions.SupportJsonp)
					options.OutputFormatters.Add(new JsonpOutputFormatter(serializerSettings, ArrayPool<char>.Shared, options, jsonOptions.Value));
				if (formatOptions.SupportBson)
					options.OutputFormatters.Add(new BsonOutputFormatter(serializerSettings));
				if (formatOptions.SupportRazor)
					options.OutputFormatters.Add(new RazorOutputFormatter());
				if (formatOptions.SupportFormUrlEncoded || formatOptions.SupportMultipartForm)
					options.InputFormatters.Insert(0, new FormInputParametersInputFormatter(formatOptions.SupportFormUrlEncoded, formatOptions.SupportMultipartForm));
			});

			return mvcBuilder;
		}

		/// <summary>
		/// Adds a format that streams results directly from the database (see <see cref="IFormatPlug"/>).
		/// </summary>
		public static void AddFormatPlug(IFormatPlug formatPlug)
		{
			if (formatPlug == null)
				throw new ArgumentNullException(nameof(formatPlug));

			if (_FormatPlugs.Contains(formatPlug) || _FormatPlugs.Any(p => p.GetType() == formatPlug.GetType()))
				return;

			_FormatPlugs.Add(formatPlug);
			MapFormat(formatPlug.FormatShortName, formatPlug.DefaultMediaType);
		}

		private static void MapFormat(string format, string mediaType)
		{
			if (!_FormatMappings.ContainsKey(format))
				_FormatMappings.Add(format, mediaType);
		}

		#endregion
	}
}
