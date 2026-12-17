// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using RazorEngineCore;
using DbParallel.DataAccess;
using DataBooster.DbWebApi.Razor;

namespace DataBooster.DbWebApi.Formatters
{
	/// <summary>
	/// Renders a <see cref="RazorContext"/> through a Razor template (text/razor), using RazorEngineCore.
	/// Replaces the RazorEngine (.NET Framework) based RazorMediaTypeFormatter.
	/// </summary>
	public class RazorOutputFormatter : TextOutputFormatter
	{
		private const int MaxCachedTemplates = 512;
		private static readonly ConcurrentDictionary<string, IRazorEngineCompiledTemplate<DbWebApiRazorTemplate>> _CompiledTemplates =
			new ConcurrentDictionary<string, IRazorEngineCompiledTemplate<DbWebApiRazorTemplate>>(StringComparer.Ordinal);
		private static readonly RazorEngine _RazorEngine = new RazorEngine();

		public RazorOutputFormatter()
		{
			SupportedMediaTypes.Add(MediaTypeConstants.TextRazor);
			SupportedMediaTypes.Add(MediaTypeConstants.ApplicationRazor);

			SupportedEncodings.Add(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));
			SupportedEncodings.Add(new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true));
		}

		protected override bool CanWriteType(Type type)
		{
			return type == typeof(RazorContext);
		}

		public override async Task WriteResponseBodyAsync(OutputFormatterWriteContext context, Encoding selectedEncoding)
		{
			if (!(context.Object is RazorContext razorContext))
				throw new ArgumentException("value is not RazorContext");

			var template = GetCompiledTemplate(razorContext.RazorTemplate);
			string output = await template.RunAsync(t =>
			{
				t.Model = razorContext.Model;
				t.HtmlEncode = razorContext.RazorEncoding == RazorEncoding.Html;
			});

			await context.HttpContext.Response.WriteAsync(output, selectedEncoding);
		}

		internal static IRazorEngineCompiledTemplate<DbWebApiRazorTemplate> GetCompiledTemplate(string templateText)
		{
			if (_CompiledTemplates.TryGetValue(templateText, out var compiled))
				return compiled;

			if (_CompiledTemplates.Count >= MaxCachedTemplates)
				_CompiledTemplates.Clear();

			return _CompiledTemplates.GetOrAdd(templateText, text => _RazorEngine.Compile<DbWebApiRazorTemplate>(text, builder =>
			{
				builder.AddAssemblyReference(typeof(BindableDynamicObject));
				builder.AddAssemblyReference(typeof(SerializableResponseData));
				builder.AddAssemblyReference(typeof(Microsoft.CSharp.RuntimeBinder.Binder));
				builder.AddUsing("System.Linq");
				builder.AddUsing("System.Collections.Generic");
				builder.AddUsing("DbParallel.DataAccess");
			}));
		}
	}
}
