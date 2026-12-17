using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Newtonsoft.Json.Bson;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DataBooster.DbWebApi.Tests
{
	[Collection(SqlServerCollection.Name)]
	public class SqlServerIntegrationTests
	{
		private const string GetPeople = "/DbWebApiTest.dbo.get_people";
		private readonly SqlServerFixture _Db;
		private HttpClient Client => _Db.Client;

		public SqlServerIntegrationTests(SqlServerFixture db)
		{
			_Db = db;
		}

		private static async Task<JObject> ReadJsonAsync(HttpResponseMessage response)
		{
			string body = await response.Content.ReadAsStringAsync();
			Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body}");
			return JObject.Parse(body);
		}

		[Fact]
		public async Task Json_by_path_extension_returns_result_sets_output_parameters_and_return_value()
		{
			_Db.SkipIfUnavailable();

			var json = await ReadJsonAsync(await Client.GetAsync(GetPeople + "/json?min_id=2"));

			var rows = (JArray)json["ResultSets"][0];
			Assert.Equal(2, rows.Count);
			Assert.Equal("Alan Turing", (string)rows[0]["full_name"]);
			Assert.Equal(2000.25m, (decimal)rows[0]["salary"]);
			Assert.Equal(2, (int)json["OutputParameters"]["out_count"]);
			Assert.Equal(7, (int)json["ReturnValue"]);
		}

		[Fact]
		public async Task Post_json_body_binds_input_parameters()
		{
			_Db.SkipIfUnavailable();

			var content = new StringContent("{\"a\": 40, \"b\": 2}", Encoding.UTF8, "application/json");
			var json = await ReadJsonAsync(await Client.PostAsync("/DbWebApiTest.dbo.add_numbers/json", content));

			Assert.Equal(42, (int)json["OutputParameters"]["sum"]);
		}

		[Fact]
		public async Task Query_string_supplements_body_and_JsonInput_is_honoured()
		{
			_Db.SkipIfUnavailable();

			var content = new StringContent("{\"a\": 1}", Encoding.UTF8, "application/json");
			var json = await ReadJsonAsync(await Client.PostAsync("/DbWebApiTest.dbo.add_numbers?b=5", content));
			Assert.Equal(6, (int)json["OutputParameters"]["sum"]);

			string jsonInput = Uri.EscapeDataString("{\"a\":10,\"b\":20}");
			json = await ReadJsonAsync(await Client.GetAsync("/DbWebApiTest.dbo.add_numbers/json?JsonInput=" + jsonInput));
			Assert.Equal(30, (int)json["OutputParameters"]["sum"]);
		}

		[Fact]
		public async Task Posting_an_array_bulk_executes_once_per_parameter_set()
		{
			_Db.SkipIfUnavailable();

			var content = new StringContent("[{\"a\":1,\"b\":2},{\"a\":3,\"b\":4}]", Encoding.UTF8, "application/json");
			var response = await Client.PostAsync("/DbWebApiTest.dbo.add_numbers/json", content);
			string body = await response.Content.ReadAsStringAsync();
			Assert.True(response.IsSuccessStatusCode, body);

			var results = JArray.Parse(body);
			Assert.Equal(new[] { 3, 7 }, results.Select(r => (int)r["OutputParameters"]["sum"]));
		}

		[Fact]
		public async Task NamingCase_query_string_camel_cases_column_names()
		{
			_Db.SkipIfUnavailable();

			var json = await ReadJsonAsync(await Client.GetAsync(GetPeople + "?min_id=3&NamingCase=CamelCase"));

			Assert.Equal("Grace \"Amazing\" Hopper", (string)json["ResultSets"][0][0]["fullName"]);
		}

		[Fact]
		public async Task Accept_header_selects_xml()
		{
			_Db.SkipIfUnavailable();

			var request = new HttpRequestMessage(HttpMethod.Get, GetPeople + "?min_id=1");
			request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
			var response = await Client.SendAsync(request);
			string body = await response.Content.ReadAsStringAsync();

			Assert.True(response.IsSuccessStatusCode, body);
			Assert.Equal("application/xml", response.Content.Headers.ContentType.MediaType);
			var xml = System.Xml.Linq.XDocument.Parse(body);
			Assert.Equal("StoredProcedureResponse", xml.Root.Name.LocalName);
			Assert.Contains("Ada Lovelace", body);
		}

		[Fact]
		public async Task Cors_lets_browsers_send_credentials_and_read_the_download_file_name()
		{
			_Db.SkipIfUnavailable();

			var request = new HttpRequestMessage(HttpMethod.Get, "/DbWebApiTest.dbo.get_people/csv?FileName=people");
			request.Headers.Add("Origin", "https://app.example");
			var response = await Client.SendAsync(request);

			Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
			Assert.Equal("https://app.example", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
			Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
			Assert.Contains("Content-Disposition", Assert.Single(response.Headers.GetValues("Access-Control-Expose-Headers")));
		}

		[Fact]
		public async Task Csv_streams_the_chosen_result_set_as_an_attachment()
		{
			_Db.SkipIfUnavailable();

			var response = await Client.GetAsync("/DbWebApiTest.dbo.get_people/csv?FileName=people");
			string body = await response.Content.ReadAsStringAsync();

			Assert.True(response.IsSuccessStatusCode, body);
			Assert.Equal("text/csv", response.Content.Headers.ContentType.MediaType);
			Assert.Equal("people.csv", response.Content.Headers.ContentDisposition.FileNameStar ?? response.Content.Headers.ContentDisposition.FileName);

			var lines = body.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
			Assert.Equal("person_id,full_name,birth_date,salary", lines[0]);
			Assert.Equal("1,Ada Lovelace,1815-12-10,1000.50", lines[1]);
			Assert.Equal("3,\"Grace \"\"Amazing\"\" Hopper\",1906-12-09,", lines[3]);

			string second = await (await Client.GetAsync("/DbWebApiTest.dbo.two_sets?format=csv&ResultSet=1")).Content.ReadAsStringAsync();
			Assert.Equal("c\r\n2\r\n", second);
		}

		[Fact]
		public async Task Xlsx_returns_a_workbook_with_one_sheet_per_result_set()
		{
			_Db.SkipIfUnavailable();

			var response = await Client.GetAsync("/DbWebApiTest.dbo.two_sets/xlsx");
			Assert.True(response.IsSuccessStatusCode);
			Assert.Equal(MediaTypeConstants.ApplicationVndOpenXmlSheet, response.Content.Headers.ContentType.MediaType);

			using (var stream = new MemoryStream(await response.Content.ReadAsByteArrayAsync()))
			using (var workbook = new XLWorkbook(stream))
			{
				Assert.Equal(2, workbook.Worksheets.Count);
				var sheet1 = workbook.Worksheet("Sheet1");
				Assert.Equal("a", sheet1.Cell(1, 1).GetString());
				Assert.Equal(1, sheet1.Cell(2, 1).GetValue<int>());
				Assert.Equal("x", sheet1.Cell(2, 2).GetString());
				Assert.Equal(2, workbook.Worksheet("Sheet2").Cell(2, 1).GetValue<int>());
			}
		}

		[Fact]
		public async Task Jsonp_wraps_json_in_the_callback_and_rejects_unsafe_callbacks()
		{
			_Db.SkipIfUnavailable();

			var response = await Client.GetAsync("/DbWebApiTest.dbo.add_numbers?a=1&b=1&callback=app.onData&jsonpState=42");
			string body = await response.Content.ReadAsStringAsync();

			Assert.True(response.IsSuccessStatusCode, body);
			Assert.Equal("application/javascript", response.Content.Headers.ContentType.MediaType);
			Assert.StartsWith("app.onData({", body);
			Assert.EndsWith("}, 42);", body);

			var bad = await Client.GetAsync("/DbWebApiTest.dbo.add_numbers/jsonp?a=1&b=1&callback=" + Uri.EscapeDataString("alert(1)//"));
			Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
		}

		[Fact]
		public async Task Razor_renders_a_template_against_the_response()
		{
			_Db.SkipIfUnavailable();

			string template = "@foreach (var row in Model.ResultSets[0]) {<text>@row.person_id=@row.full_name;</text>}count=@Model.OutputParameters.out_count";
			var response = await Client.GetAsync(GetPeople + "/razor?min_id=2&RazorTemplate=" + Uri.EscapeDataString(template));
			string body = await response.Content.ReadAsStringAsync();

			Assert.True(response.IsSuccessStatusCode, body);
			Assert.Equal("2=Alan Turing;3=Grace \"Amazing\" Hopper;count=2", body);

			response = await Client.GetAsync(GetPeople + "/razor?min_id=3&RazorEncoding=Html&RazorTemplate=" + Uri.EscapeDataString("@Model.ResultSets[0][0].full_name"));
			Assert.Equal("Grace &quot;Amazing&quot; Hopper", await response.Content.ReadAsStringAsync());
		}

		[Fact]
		public async Task Bson_returns_a_binary_document()
		{
			_Db.SkipIfUnavailable();

			var response = await Client.GetAsync("/DbWebApiTest.dbo.add_numbers/bson?a=2&b=3");
			Assert.True(response.IsSuccessStatusCode);
			Assert.Equal(MediaTypeConstants.ApplicationBson, response.Content.Headers.ContentType.MediaType);

			using (var reader = new BsonDataReader(new MemoryStream(await response.Content.ReadAsByteArrayAsync())))
			{
				var doc = JObject.Load(reader);
				Assert.Equal(5, (int)doc["OutputParameters"]["sum"]);
			}
		}

		[Fact]
		public async Task Form_urlencoded_body_binds_input_parameters()
		{
			_Db.SkipIfUnavailable();

			var form = new FormUrlEncodedContent(new[] { new System.Collections.Generic.KeyValuePair<string, string>("a", "8"), new("b", "9") });
			var json = await ReadJsonAsync(await Client.PostAsync("/DbWebApiTest.dbo.add_numbers/json", form));

			Assert.Equal(17, (int)json["OutputParameters"]["sum"]);
		}

		[Fact]
		public async Task Multipart_upload_passes_file_bytes_to_a_binary_parameter()
		{
			_Db.SkipIfUnavailable();

			var multipart = new MultipartFormDataContent
			{
				{ new StringContent("report"), "label" },
				{ new ByteArrayContent(new byte[1234]), "data", "upload.bin" }
			};
			var json = await ReadJsonAsync(await Client.PostAsync("/DbWebApiTest.dbo.echo_bytes/json", multipart));

			Assert.Equal(1234, (int)json["ResultSets"][0][0]["byte_count"]);
			Assert.Equal("report", (string)json["ResultSets"][0][0]["label"]);
		}

		[Fact]
		public async Task Json_array_of_objects_becomes_a_table_valued_parameter()
		{
			_Db.SkipIfUnavailable();

			var content = new StringContent("{\"items\": [{\"n\": 5}, {\"n\": 6}, {\"n\": 7}]}", Encoding.UTF8, "application/json");
			var json = await ReadJsonAsync(await Client.PostAsync("/DbWebApiTest.dbo.sum_tvp", content));

			Assert.Equal(18, (int)json["ResultSets"][0][0]["total"]);
			Assert.Equal(3, (int)json["ResultSets"][0][0]["item_count"]);
		}

		[Fact]
		public async Task Base64_string_is_decoded_for_a_binary_parameter()
		{
			_Db.SkipIfUnavailable();

			string base64 = Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5 });
			var json = await ReadJsonAsync(await Client.GetAsync("/DbWebApiTest.dbo.echo_bytes?data=" + Uri.EscapeDataString(base64)));

			Assert.Equal(5, (int)json["ResultSets"][0][0]["byte_count"]);
		}

		[Fact]
		public async Task Database_errors_are_returned_as_server_errors()
		{
			_Db.SkipIfUnavailable();

			var response = await Client.GetAsync("/DbWebApiTest.dbo.no_such_procedure/json");
			Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

			// Same error body as ASP.NET Web API 2, which the DbWebApi clients parse.
			var error = JObject.Parse(await response.Content.ReadAsStringAsync());
			Assert.Equal("An error has occurred.", (string)error["Message"]);
			Assert.Contains("no_such_procedure", (string)error["ExceptionMessage"]);
			Assert.False(string.IsNullOrEmpty((string)error["ExceptionType"]));
		}
	}
}
