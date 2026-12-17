// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.Text;
using System.Buffers;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Newtonsoft.Json;

namespace DataBooster.DbWebApi.Formatters
{
	/// <summary>
	/// Writes JSON wrapped in a JavaScript callback: <c>callback(json[, jsonpState]);</c>
	/// </summary>
	public partial class JsonpOutputFormatter : NewtonsoftJsonOutputFormatter
	{
		// A JavaScript identifier path such as "cb", "app.handlers.cb" or "jQuery123_456". Anything else is rejected,
		// so a crafted callback cannot inject script into the response.
		[GeneratedRegex(@"^[A-Za-z_$][\w$]*(\.[A-Za-z_$][\w$]*|\[\d+\])*$")]
		private static partial Regex CallbackPattern();

		[GeneratedRegex(@"^(-?\d+(\.\d+)?|true|false|null)$")]
		private static partial Regex LiteralPattern();

		public JsonpOutputFormatter(JsonSerializerSettings serializerSettings, ArrayPool<char> charPool, MvcOptions mvcOptions, MvcNewtonsoftJsonOptions jsonOptions)
			: base(serializerSettings, charPool, mvcOptions, jsonOptions)
		{
			SupportedMediaTypes.Clear();
			SupportedMediaTypes.Add(MediaTypeConstants.ApplicationJavascript);
			SupportedMediaTypes.Add(MediaTypeConstants.ApplicationJsonp);
			SupportedMediaTypes.Add(MediaTypeConstants.TextJavascript);
		}

		public override async Task WriteResponseBodyAsync(OutputFormatterWriteContext context, Encoding selectedEncoding)
		{
			HttpRequest request = context.HttpContext.Request;
			var queryStrings = request.GetQueryStringDictionary();
			string callback = queryStrings.GetQueryParameterValue(DbWebApiOptions.QueryStringContract.JsonpCallbackParameterName);

			if (string.IsNullOrWhiteSpace(callback))
			{
				await base.WriteResponseBodyAsync(context, selectedEncoding);
				return;
			}

			callback = callback.Trim();

			if (!CallbackPattern().IsMatch(callback))
			{
				context.HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
				return;
			}

			string jsonpState = queryStrings.GetQueryParameterValue(DbWebApiOptions.QueryStringContract.JsonpStateParameterName);
			var body = context.HttpContext.Response.Body;

			await body.WriteAsync(selectedEncoding.GetBytes(callback + "("));
			await base.WriteResponseBodyAsync(context, selectedEncoding);

			if (!string.IsNullOrEmpty(jsonpState))
			{
				// Numbers and literals pass through as before; anything else becomes a JavaScript string literal.
				string stateLiteral = LiteralPattern().IsMatch(jsonpState) ? jsonpState : JsonConvert.ToString(jsonpState);
				await body.WriteAsync(selectedEncoding.GetBytes(", " + stateLiteral));
			}

			await body.WriteAsync(selectedEncoding.GetBytes(");"));
		}
	}
}
