// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using DbParallel.DataAccess;
using DataBooster.DbWebApi.DataAccess;

namespace DataBooster.DbWebApi.Csv
{
	public class CsvFormatPlug : IFormatPlug
	{
		private static readonly string[] _SupportedMediaTypes = { MediaTypeConstants.TextCsv };

		public string DefaultMediaType
		{
			get { return MediaTypeConstants.TextCsv; }
		}

		public IEnumerable<string> SupportedMediaTypes
		{
			get { return _SupportedMediaTypes; }
		}

		public string FormatShortName
		{
			get { return "csv"; }
		}

		private static int GetQueryResultSetIndex(IDictionary<string, object> queryStrings, string queryName)
		{
			string queryResultSet = queryStrings.GetQueryParameterValue(queryName);

			if (!string.IsNullOrEmpty(queryResultSet))
			{
				int resultSetIndex;

				if (int.TryParse(queryResultSet, out resultSetIndex))
					if (resultSetIndex > 0 && resultSetIndex < 1024)
						return resultSetIndex;
			}

			return 0;
		}

		public IActionResult Respond(ControllerBase controller, string sp, IDictionary<string, object> parameters,
			string negotiatedMediaType, Encoding negotiatedEncoding)
		{
			IDictionary<string, object> queryStrings = controller.Request.GetQueryStringDictionary();
			int[] resultSetChoices = new int[] { GetQueryResultSetIndex(queryStrings, DbWebApiOptions.QueryStringContract.ResultSetParameterName) };
			Encoding encoding = negotiatedEncoding ?? new UTF8Encoding(false);
			string fileName = queryStrings.GetQueryFileName(DbWebApiOptions.QueryStringContract.FileNameParameterName, FormatShortName);

			return new StreamingDbResult(negotiatedMediaType ?? DefaultMediaType, encoding, fileName, response =>
			{
				// DataAccess reads rows synchronously, so allow synchronous writes for this response only.
				// This streams rows to the client as they are read instead of buffering the whole file.
				var bodyControl = response.HttpContext.Features.Get<IHttpBodyControlFeature>();
				if (bodyControl != null)
					bodyControl.AllowSynchronousIO = true;

				using (var textWriter = new StreamWriter(response.Body, encoding, 16 * 1024, leaveOpen: true))
				using (DalCenter dbContext = new DalCenter(queryStrings))
				{
					CsvExporter csvExporter = new CsvExporter(textWriter);

					dbContext.ExecuteDbApi(sp, parameters, null,
						readHeader =>
						{
							csvExporter.WriteHeader(dbContext.NameAllFields(readHeader));
						},
						readRow =>
						{
							object[] values = new object[csvExporter.ColumnCount];

							readRow.GetColumnValues(values);
							csvExporter.WriteRow(values);
						},
						null, null, resultSetChoices);

					csvExporter.Flush();
					textWriter.Flush();
				}
			});
		}
	}

	/// <summary>
	/// Writes a file download whose body is produced synchronously by a callback.
	/// </summary>
	internal sealed class StreamingDbResult : IActionResult
	{
		private readonly string _ContentType;
		private readonly Encoding _Encoding;
		private readonly string _FileName;
		private readonly System.Action<HttpResponse> _WriteBody;

		public StreamingDbResult(string contentType, Encoding encoding, string fileName, System.Action<HttpResponse> writeBody)
		{
			_ContentType = contentType;
			_Encoding = encoding;
			_FileName = fileName;
			_WriteBody = writeBody;
		}

		public System.Threading.Tasks.Task ExecuteResultAsync(ActionContext context)
		{
			HttpResponse response = context.HttpContext.Response;
			var contentType = new MediaTypeHeaderValue(_ContentType) { Encoding = _Encoding };

			response.ContentType = contentType.ToString();
			response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileNameStar = _FileName, FileName = _FileName }.ToString();

			_WriteBody(response);

			return System.Threading.Tasks.Task.CompletedTask;
		}
	}
}
