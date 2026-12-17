using System;
using System.IO;
using System.Xml;
using DbParallel.DataAccess;
using Xunit;

namespace DataBooster.DbWebApi.Tests
{
	public class NetDataContractSerializerTests
	{
		[Theory]
		[InlineData(42)]
		[InlineData("text")]
		[InlineData(12.5)]
		[InlineData(true)]
		public void Round_trips_allowed_scalar_types(object value)
		{
			Assert.Equal(value, RoundTrip(value));
		}

		[Fact]
		public void Round_trips_dates_guids_and_bytes()
		{
			var date = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Unspecified);
			Assert.Equal(date, RoundTrip(date));

			var guid = Guid.NewGuid();
			Assert.Equal(guid, RoundTrip(guid));

			Assert.Equal(new byte[] { 1, 2, 3 }, (byte[])RoundTrip(new byte[] { 1, 2, 3 }));
			Assert.Equal(1.25m, RoundTrip(1.25m));
		}

		[Fact]
		public void Refuses_types_outside_the_allow_list()
		{
			string xml = "<v xmlns:z=\"http://schemas.microsoft.com/2003/10/Serialization/\" z:Type=\"System.Diagnostics.Process\" z:Assembly=\"0\">x</v>";

			using (var reader = XmlReader.Create(new StringReader(xml)))
				Assert.Throws<NotSupportedException>(() => new NetDataContractSerializer().ReadObject(reader, false));
		}

		private static object RoundTrip(object value)
		{
			var buffer = new StringWriter();
			using (var writer = XmlWriter.Create(buffer))
			{
				writer.WriteStartElement("v");
				new NetDataContractSerializer().WriteObjectContent(writer, value);
				writer.WriteEndElement();
			}

			using (var reader = XmlReader.Create(new StringReader(buffer.ToString())))
				return new NetDataContractSerializer().ReadObject(reader, false);
		}
	}

	public class InputParametersTests
	{
		[Fact]
		public void Json_object_binds_named_parameters_and_array_binds_bulk_sets()
		{
			var single = Newtonsoft.Json.JsonConvert.DeserializeObject<InputParameters>("{\"a\":1,\"list\":[1,2]}");
			Assert.False(single.ForBulkExecuting);
			Assert.Equal(1L, single.Parameters["a"]);
			Assert.Equal(new object[] { 1L, 2L }, (object[])single.Parameters["list"]);

			var bulk = Newtonsoft.Json.JsonConvert.DeserializeObject<InputParameters>("[{\"a\":1},{\"a\":2}]");
			Assert.True(bulk.ForBulkExecuting);
			Assert.Equal(2, bulk.BulkParameters.Count);
		}

		[Fact]
		public void Xml_body_binds_parameters_including_nil_values()
		{
			const string xml = "<Parameters xmlns:i=\"http://www.w3.org/2001/XMLSchema-instance\"><a>5</a><b i:nil=\"true\" /></Parameters>";
			var serializer = new System.Xml.Serialization.XmlSerializer(typeof(InputParameters));
			var parameters = (InputParameters)serializer.Deserialize(new StringReader(xml));

			Assert.Equal("5", parameters.Parameters["a"]);
			Assert.Equal(DBNull.Value, parameters.Parameters["b"]);
		}

		[Fact]
		public void SetParameter_adds_or_replaces_in_every_bulk_set()
		{
			var bulk = Newtonsoft.Json.JsonConvert.DeserializeObject<InputParameters>("[{\"a\":1},{\"a\":2,\"user\":\"x\"}]");
			bulk.SetParameter("user", "me");

			Assert.All(bulk.BulkParameters, p => Assert.Equal("me", p["user"]));
		}
	}
}
