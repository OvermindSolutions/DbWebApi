// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace DataBooster.DbWebApi.Formatters
{
	/// <summary>
	/// Binds <see cref="InputParameters"/> from <c>application/x-www-form-urlencoded</c> and <c>multipart/form-data</c> bodies.
	/// Uploaded files become byte[] parameter values keyed by their form field name.
	/// </summary>
	public class FormInputParametersInputFormatter : InputFormatter
	{
		public FormInputParametersInputFormatter(bool supportFormUrlEncoded = true, bool supportMultipartForm = true)
		{
			if (supportFormUrlEncoded)
				SupportedMediaTypes.Add(MediaTypeConstants.ApplicationFormUrlEncoded);
			if (supportMultipartForm)
				SupportedMediaTypes.Add(MediaTypeConstants.MultipartFormData);
		}

		protected override bool CanReadType(Type type)
		{
			return type == typeof(InputParameters);
		}

		public override async Task<InputFormatterResult> ReadRequestBodyAsync(InputFormatterContext context)
		{
			HttpRequest request = context.HttpContext.Request;
			IFormCollection form = await request.ReadFormAsync(context.HttpContext.RequestAborted);
			var pairs = new List<KeyValuePair<string, object>>();

			foreach (var field in form)
				foreach (string value in field.Value)
					pairs.Add(new KeyValuePair<string, object>(field.Key, value));

			foreach (IFormFile file in form.Files)
			{
				using (var memory = new MemoryStream())
				{
					await file.CopyToAsync(memory, context.HttpContext.RequestAborted);
					pairs.Add(new KeyValuePair<string, object>(file.Name, memory.ToArray()));
				}
			}

			return await InputFormatterResult.SuccessAsync(new InputParameters(pairs));
		}
	}
}
