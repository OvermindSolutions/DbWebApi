// Minimal, safe stand-in for System.Runtime.Serialization.NetDataContractSerializer,
// which does not exist on modern .NET (it allowed arbitrary type instantiation and was removed).
// It keeps the ".NET type schema" XML shape (z:Type / z:Assembly attributes) for the scalar
// database values that DataAccess writes, and refuses any type outside a fixed allow-list on read.

using System;
using System.Xml;
using System.Collections.Generic;

namespace DbParallel.DataAccess
{
	public sealed class NetDataContractSerializer
	{
		public const string Namespace = "http://schemas.microsoft.com/2003/10/Serialization/";
		private const string XsiNamespace = "http://www.w3.org/2001/XMLSchema-instance";

		private static readonly Dictionary<string, Type> _AllowedTypes = BuildAllowedTypes();

		private static Dictionary<string, Type> BuildAllowedTypes()
		{
			Type[] types = { typeof(string), typeof(bool), typeof(char), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort),
				typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal),
				typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan), typeof(Guid), typeof(byte[]) };

			var map = new Dictionary<string, Type>(StringComparer.Ordinal);
			foreach (Type t in types)
				map.Add(t.FullName, t);
			return map;
		}

		public void WriteObjectContent(XmlWriter writer, object value)
		{
			if (writer == null)
				throw new ArgumentNullException(nameof(writer));

			if (value == null || Convert.IsDBNull(value))
			{
				writer.WriteAttributeString("nil", XsiNamespace, "true");
				return;
			}

			Type type = value.GetType();
			if (!_AllowedTypes.ContainsKey(type.FullName))
				throw new NotSupportedException($"Type '{type.FullName}' cannot be written with the .NET type schema.");

			writer.WriteAttributeString("Type", Namespace, type.FullName);
			writer.WriteAttributeString("Assembly", Namespace, "0");
			writer.WriteString(ToXmlString(value));
		}

		public object ReadObject(XmlReader reader, bool verifyObjectName)
		{
			if (reader == null)
				throw new ArgumentNullException(nameof(reader));

			reader.MoveToContent();

			string nil = reader.GetAttribute("nil", XsiNamespace);
			if (nil != null && XmlConvert.ToBoolean(nil))
			{
				reader.Skip();
				return null;
			}

			string typeName = reader.GetAttribute("Type", Namespace);
			string text = reader.ReadElementContentAsString();

			if (string.IsNullOrEmpty(typeName))
				return text;

			if (!_AllowedTypes.TryGetValue(typeName, out Type type))
				throw new NotSupportedException($"Type '{typeName}' is not allowed in the .NET type schema.");

			return FromXmlString(text, type);
		}

		private static string ToXmlString(object value)
		{
			switch (value)
			{
				case string s: return s;
				case bool b: return XmlConvert.ToString(b);
				case char c: return XmlConvert.ToString((int)c);
				case DateTime dt: return XmlConvert.ToString(dt, XmlDateTimeSerializationMode.RoundtripKind);
				case DateTimeOffset dto: return XmlConvert.ToString(dto);
				case TimeSpan ts: return XmlConvert.ToString(ts);
				case Guid g: return g.ToString();
				case byte[] bytes: return Convert.ToBase64String(bytes);
				case IFormattable f: return f.ToString(null, System.Globalization.CultureInfo.InvariantCulture);
				default: return value.ToString();
			}
		}

		private static object FromXmlString(string text, Type type)
		{
			if (type == typeof(string)) return text;
			if (type == typeof(bool)) return XmlConvert.ToBoolean(text);
			if (type == typeof(char)) return (char)XmlConvert.ToInt32(text);
			if (type == typeof(DateTime)) return XmlConvert.ToDateTime(text, XmlDateTimeSerializationMode.RoundtripKind);
			if (type == typeof(DateTimeOffset)) return XmlConvert.ToDateTimeOffset(text);
			if (type == typeof(TimeSpan)) return XmlConvert.ToTimeSpan(text);
			if (type == typeof(Guid)) return XmlConvert.ToGuid(text);
			if (type == typeof(byte[])) return Convert.FromBase64String(text);
			return Convert.ChangeType(text, type, System.Globalization.CultureInfo.InvariantCulture);
		}
	}
}
