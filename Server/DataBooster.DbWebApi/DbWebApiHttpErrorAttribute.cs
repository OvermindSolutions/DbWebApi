// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.Net;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DataBooster.DbWebApi
{
	/// <summary>When error details (exception message, type, stack trace) are written into error responses.</summary>
	public enum IncludeErrorDetailPolicy
	{
		/// <summary>Only for requests from the local machine (the ASP.NET Web API 2 default).</summary>
		LocalOnly,
		Always,
		Never
	}

	/// <summary>
	/// Turns an unhandled exception into the same JSON/XML error body ASP.NET Web API 2 produced
	/// (<c>Message</c>, <c>ExceptionMessage</c>, <c>ExceptionType</c>, <c>StackTrace</c>, <c>InnerException</c>),
	/// which the DbWebApi .NET, PowerShell and Angular clients read. Put it on your DbWebApi controller.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
	public class DbWebApiHttpErrorAttribute : ExceptionFilterAttribute
	{
		public override void OnException(ExceptionContext context)
		{
			bool includeDetail = ShouldIncludeErrorDetail(context.HttpContext);

			context.Result = new ObjectResult(CreateHttpError(context.Exception, includeDetail, true))
			{
				StatusCode = StatusCodes.Status500InternalServerError
			};
			context.ExceptionHandled = true;
		}

		internal static bool ShouldIncludeErrorDetail(HttpContext httpContext)
		{
			switch (DbWebApiOptions.IncludeErrorDetailPolicy)
			{
				case IncludeErrorDetailPolicy.Always:
					return true;
				case IncludeErrorDetailPolicy.Never:
					return false;
				default:
					IPAddress remote = httpContext.Connection.RemoteIpAddress;
					return remote == null || IPAddress.IsLoopback(remote) || remote.Equals(httpContext.Connection.LocalIpAddress);
			}
		}

		internal static Dictionary<string, object> CreateHttpError(Exception exception, bool includeDetail, bool isOuter)
		{
			var error = new Dictionary<string, object>();

			if (isOuter)
				error["Message"] = "An error has occurred.";

			if (includeDetail && exception != null)
			{
				error["ExceptionMessage"] = exception.Message;
				error["ExceptionType"] = exception.GetType().FullName;
				error["StackTrace"] = exception.StackTrace;

				if (exception.InnerException != null)
					error["InnerException"] = CreateHttpError(exception.InnerException, true, true);
			}

			return error;
		}
	}
}
