// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System.Text;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;

namespace DataBooster.DbWebApi
{
	/// <summary>
	/// A response format that streams results straight from the database reader (e.g. CSV, xlsx),
	/// bypassing the MVC output formatters.
	/// </summary>
	public interface IFormatPlug
	{
		string DefaultMediaType { get; }
		IEnumerable<string> SupportedMediaTypes { get; }
		string FormatShortName { get; }

		IActionResult Respond(ControllerBase controller, string sp, IDictionary<string, object> parameters,
			string negotiatedMediaType, Encoding negotiatedEncoding);
	}
}
