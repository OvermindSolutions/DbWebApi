// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using DbParallel.DataAccess;
using DataBooster.DbWebApi.Razor;
using DataBooster.DbWebApi.DataAccess;

namespace DataBooster.DbWebApi
{
	public static partial class WebApiExtensions
	{
		private static readonly Collection<IFormatPlug> _FormatPlugs = new Collection<IFormatPlug>();
		private static readonly Dictionary<string, string> _FormatMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		private static readonly HashSet<string> _RazorMediaTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		private static bool _JsonpEnabled;

		/// <summary>
		/// Kept for source compatibility. Query strings are now cached per request in HttpContext.Items, so this has no effect.
		/// </summary>
		[Obsolete("Query strings are cached per request; this setting is no longer used.")]
		public static TimeSpan QueryStringCacheLifetime { get; set; } = TimeSpan.FromSeconds(180);

		#region Negotiation

		/// <summary>
		/// Works out which media type the client asked for, in the same order of precedence as DbWebApi 1.x:
		/// the format query string (e.g. ?format=csv), then the {ext}/{format} route value (e.g. /sp/csv),
		/// then a JSONP callback query string, then the Accept header.
		/// Returns null when MVC's own content negotiation should decide (JSON/XML).
		/// </summary>
		internal static string NegotiateMediaType(this HttpRequest request)
		{
			string format = request.GetQueryStringDictionary().GetQueryParameterValue(DbWebApiOptions.QueryStringContract.MediaTypeParameterName);

			if (string.IsNullOrEmpty(format))
				format = (request.RouteValues["ext"] ?? request.RouteValues["format"]) as string;

			if (!string.IsNullOrEmpty(format) && _FormatMappings.TryGetValue(format.Trim().TrimStart('.'), out string mappedMediaType))
				return mappedMediaType;

			if (_JsonpEnabled && !string.IsNullOrWhiteSpace(request.GetQueryStringDictionary().GetQueryParameterValue(DbWebApiOptions.QueryStringContract.JsonpCallbackParameterName)))
				return MediaTypeConstants.ApplicationJavascript;

			var accepts = request.GetTypedHeaders().Accept;

			if (accepts != null && accepts.Count > 0)
				foreach (var accept in accepts.OrderByDescending(a => a.Quality ?? 1.0))
				{
					string mediaType = accept.MediaType.Value;

					if (MatchFormatPlug(mediaType) != null || _RazorMediaTypes.Contains(mediaType))
						return mediaType;

					if (accept.MatchesAllTypes)
						break;
				}

			return null;
		}

		internal static Encoding NegotiateEncoding(this HttpRequest request)
		{
			var acceptCharsets = request.GetTypedHeaders().AcceptCharset;

			if (acceptCharsets != null)
				foreach (var charset in acceptCharsets.OrderByDescending(c => c.Quality ?? 1.0))
				{
					string name = charset.Value.Value;

					if (string.Equals(name, "utf-8", StringComparison.OrdinalIgnoreCase))
						break;
					if (string.Equals(name, "utf-16", StringComparison.OrdinalIgnoreCase))
						return new UnicodeEncoding(bigEndian: false, byteOrderMark: true);
				}

			return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
		}

		private static IFormatPlug MatchFormatPlug(string mediaType)
		{
			if (string.IsNullOrEmpty(mediaType))
				return null;

			foreach (IFormatPlug formatPlug in _FormatPlugs)
				if (string.Equals(formatPlug.DefaultMediaType, mediaType, StringComparison.OrdinalIgnoreCase)
					|| formatPlug.SupportedMediaTypes.Contains(mediaType, StringComparer.OrdinalIgnoreCase))
					return formatPlug;

			return null;
		}

		private static ObjectResult CreateObjectResult(object value, string mediaType)
		{
			var result = new OkObjectResult(value);

			if (!string.IsNullOrEmpty(mediaType))
				result.ContentTypes.Add(mediaType);

			return result;
		}

		#endregion

		/// <summary>
		/// <para>ExecuteDbApi is the DbWebApi extension method to ControllerBase.</para>
		/// </summary>
		/// <param name="controller">Your controller to invoke this extension method</param>
		/// <param name="sp">Specifies the fully qualified name of database stored procedure or function</param>
		/// <param name="parameters">Specifies required parameters as name-value pairs</param>
		/// <returns>An action result that carries the data returned by the database</returns>
		public static IActionResult ExecuteDbApi(this ControllerBase controller, string sp, IDictionary<string, object> parameters)
		{
			if (controller == null)
				throw new ArgumentNullException(nameof(controller));

			try
			{
				HttpRequest request = controller.Request;
				string mediaType = request.NegotiateMediaType();
				IFormatPlug formatPlug = MatchFormatPlug(mediaType);

				if (formatPlug != null)
					return formatPlug.Respond(controller, sp, parameters, mediaType, request.NegotiateEncoding());

				using (DalCenter dbContext = new DalCenter(request.GetQueryStringDictionary()))
				{
					if (mediaType != null && _RazorMediaTypes.Contains(mediaType))
						return CreateObjectResult(new RazorContext(dbContext.ExecuteDbApi(sp, parameters), parameters ?? request.GetQueryStringDictionary()), mediaType);

					return CreateObjectResult(dbContext.ExecuteDbApi(sp, parameters), mediaType);
				}
			}
			finally
			{
				CleanupCache();
			}
		}

		/// <summary>
		/// Bulk execute a DbApi with a IList&lt;IDictionary&lt;string, object&gt;&gt; (a collection of input parameters collection)
		/// </summary>
		/// <typeparam name="T">IDictionary&lt;string, object&gt;</typeparam>
		/// <param name="controller">Your controller to invoke this extension method</param>
		/// <param name="sp">Specifies the fully qualified name of database stored procedure or function</param>
		/// <param name="bulkParameterSets">Specifies a collection of required parameter dictionary for every call in the bulk execution</param>
		/// <returns>An action result that carries an array of every result data returned by the database</returns>
		public static IActionResult BulkExecuteDbApi<T>(this ControllerBase controller, string sp, IList<T> bulkParameterSets) where T : IDictionary<string, object>
		{
			if (controller == null)
				throw new ArgumentNullException(nameof(controller));

			if (bulkParameterSets == null || bulkParameterSets.Count == 0)
				return controller.BadRequest();

			try
			{
				HttpRequest request = controller.Request;
				string mediaType = request.NegotiateMediaType();

				if (mediaType != null && (MatchFormatPlug(mediaType) != null || _RazorMediaTypes.Contains(mediaType)))
					return new StatusCodeResult(StatusCodes.Status415UnsupportedMediaType);

				using (DalCenter dbContext = new DalCenter(request.GetQueryStringDictionary()))
				{
					StoredProcedureResponse[] spResponses = new StoredProcedureResponse[bulkParameterSets.Count];

					for (int i = 0; i < spResponses.Length; i++)
						spResponses[i] = dbContext.ExecuteDbApi(sp, bulkParameterSets[i]);

					return CreateObjectResult(spResponses, mediaType);
				}
			}
			finally
			{
				CleanupCache();
			}
		}

		/// <summary>
		/// <para>The main DbWebApi extension method to ControllerBase.</para>
		/// <para>This method combines ExecuteDbApi and BulkExecuteDbApi together,</para>
		/// <para>Its actual behavior determined by the InputParameters(from request body) dynamically.</para>
		/// </summary>
		/// <param name="controller">Your controller to invoke this extension method</param>
		/// <param name="sp">Specifies the fully qualified name of database stored procedure or function</param>
		/// <param name="dynParameters">The InputParameters bound from the request body</param>
		/// <returns>An action result that carries the data returned by the database</returns>
		public static IActionResult DynExecuteDbApi(this ControllerBase controller, string sp, InputParameters dynParameters)
		{
			if (dynParameters == null)
				return controller.ExecuteDbApi(sp, null);

			if (dynParameters.ForBulkExecuting)
				return controller.BulkExecuteDbApi(sp, dynParameters.BulkParameters);
			else
				return controller.ExecuteDbApi(sp, dynParameters.Parameters);
		}

		private static void CleanupCache()
		{
			SelfRecoverDerivedParametersCache();
		}
	}
}
