// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Formatters;
using Newtonsoft.Json;
using Newtonsoft.Json.Bson;

namespace DataBooster.DbWebApi.Formatters
{
	/// <summary>
	/// Writes responses as BSON (application/bson), replacing ASP.NET Web API 2's BsonMediaTypeFormatter.
	/// </summary>
	public class BsonOutputFormatter : OutputFormatter
	{
		private readonly JsonSerializerSettings _SerializerSettings;

		public BsonOutputFormatter(JsonSerializerSettings serializerSettings)
		{
			_SerializerSettings = serializerSettings ?? new JsonSerializerSettings();
			SupportedMediaTypes.Add(MediaTypeConstants.ApplicationBson);
		}

		protected override bool CanWriteType(Type type)
		{
			return type != null;
		}

		public override async Task WriteResponseBodyAsync(OutputFormatterWriteContext context)
		{
			object value = context.Object;

			using (var buffer = new MemoryStream())
			{
				using (var writer = new BsonDataWriter(buffer) { CloseOutput = false })
				{
					var serializer = JsonSerializer.Create(_SerializerSettings);

					serializer.Serialize(writer, value);
				}

				buffer.Position = 0;
				await buffer.CopyToAsync(context.HttpContext.Response.Body);
			}
		}
	}
}
