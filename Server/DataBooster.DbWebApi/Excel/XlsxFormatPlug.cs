// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using ClosedXML.Excel;
using DataBooster.DbWebApi.DataAccess;

namespace DataBooster.DbWebApi.Excel
{
	public class XlsxFormatPlug : IFormatPlug
	{
		private static readonly string[] _SupportedMediaTypes = { MediaTypeConstants.ApplicationVndOpenXmlSheet,
			MediaTypeConstants.ApplicationMsExcel, MediaTypeConstants.ApplicationXlsx };

		public string DefaultMediaType
		{
			get { return MediaTypeConstants.ApplicationVndOpenXmlSheet; }
		}

		public IEnumerable<string> SupportedMediaTypes
		{
			get { return _SupportedMediaTypes; }
		}

		public string FormatShortName
		{
			get { return "xlsx"; }
		}

		public IActionResult Respond(ControllerBase controller, string sp, IDictionary<string, object> parameters,
			string negotiatedMediaType, Encoding negotiatedEncoding)
		{
			IDictionary<string, object> queryStrings = controller.Request.GetQueryStringDictionary();
			MemoryStream memoryStream = new MemoryStream();		// An xlsx package is a zip file, so it has to be completed before it is sent.

			using (XLWorkbook workbook = new XLWorkbook())
			using (DalCenter dbContext = new DalCenter(queryStrings))
			{
				IXLWorksheet currentWorksheet = null;

				dbContext.ExecuteDbApi(sp, parameters, rs =>
					{
						currentWorksheet = workbook.AddWorksheet(string.Format("Sheet{0}", rs + 1));
					},
					readHeader =>
					{
						if (currentWorksheet != null)
						{
							string[] fieldNames = dbContext.NameAllFields(readHeader);

							for (int col = 0; col < fieldNames.Length; col++)
								currentWorksheet.Cell(1, col + 1).SetValue(fieldNames[col]).Style.Font.Bold = true;
						}
					},
					reader =>
					{
						if (currentWorksheet == null)
							return;

						int row = 1;
						object[] values = new object[reader.FieldCount];

						while (reader.Read())
						{
							row++;
							reader.GetValues(values);

							for (int col = 0; col < values.Length; col++)
								currentWorksheet.Cell(row, col + 1).Value = ToCellValue(values[col]);
						}
					},
					foot =>
					{
						if (currentWorksheet != null)
							currentWorksheet.Columns().AdjustToContents();
					}, null, null, true);

				workbook.SaveAs(memoryStream);
				memoryStream.Seek(0, SeekOrigin.Begin);
			}

			return new FileStreamResult(memoryStream, negotiatedMediaType ?? DefaultMediaType)
			{
				FileDownloadName = queryStrings.GetQueryFileName(DbWebApiOptions.QueryStringContract.FileNameParameterName, FormatShortName)
			};
		}

		internal static XLCellValue ToCellValue(object value)
		{
			switch (value)
			{
				case null:
				case DBNull _:
					return Blank.Value;
				case string s: return s;
				case bool b: return b;
				case DateTime dt: return dt;
				case DateTimeOffset dto: return dto.DateTime;
				case TimeSpan ts: return ts;
				case decimal m: return m;
				case double d: return d;
				case float f: return f;
				case long l: return l;
				case int i: return i;
				case short sh: return sh;
				case byte by: return by;
				case Guid g: return g.ToString();
				case byte[] bytes: return Convert.ToBase64String(bytes);
				default: return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
			}
		}
	}
}
