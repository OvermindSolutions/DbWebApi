// Replacement for System.Data.Linq.DBConvert, which is not part of modern .NET.
// Behaviour follows the .NET Framework reference source for the conversions DataAccess relies on.

using System;
using System.Globalization;

namespace DbParallel.DataAccess
{
	internal static class DBConvert
	{
		public static T ChangeType<T>(object value)
		{
			return (T)ChangeType(value, typeof(T));
		}

		public static object ChangeType(object value, Type type)
		{
			if (type == null)
				throw new ArgumentNullException(nameof(type));

			if (value == null || Convert.IsDBNull(value))
				return null;

			Type toType = Nullable.GetUnderlyingType(type) ?? type;
			Type fromType = value.GetType();

			if (toType.IsAssignableFrom(fromType))
				return value;

			if (toType == typeof(Guid))
			{
				if (value is string s)
					return new Guid(s);
				if (value is byte[] b)
					return new Guid(b);
			}
			else if (toType == typeof(byte[]))
			{
				if (value is Guid g)
					return g.ToByteArray();
			}
			else if (toType == typeof(char[]))
			{
				if (value is string s)
					return s.ToCharArray();
			}
			else if (toType == typeof(string))
			{
				if (value is Guid g)
					return g.ToString();
				if (value is char[] c)
					return new string(c);
				if (value is DateTimeOffset dto)
					return dto.ToString(CultureInfo.InvariantCulture);
				if (value is TimeSpan ts)
					return ts.ToString();
			}
			else if (toType.IsEnum)
			{
				if (value is string s)
					return Enum.Parse(toType, s.Trim(), true);
				return Enum.ToObject(toType, Convert.ChangeType(value, Enum.GetUnderlyingType(toType), CultureInfo.InvariantCulture));
			}
			else if (toType == typeof(TimeSpan))
			{
				if (value is string s)
					return TimeSpan.Parse(s, CultureInfo.InvariantCulture);
				if (value is DateTime dt)
					return dt.TimeOfDay;
				if (value is DateTimeOffset dto)
					return dto.TimeOfDay;
				return new TimeSpan(Convert.ToInt64(value, CultureInfo.InvariantCulture));
			}
			else if (toType == typeof(DateTimeOffset))
			{
				if (value is DateTime dt)
					return new DateTimeOffset(dt);
				if (value is string s)
					return DateTimeOffset.Parse(s, CultureInfo.InvariantCulture);
			}
			else if (toType == typeof(DateTime))
			{
				if (value is DateTimeOffset dto)
					return dto.DateTime;
			}
			else if (toType == typeof(DateOnly))
			{
				if (value is DateTime dt)
					return DateOnly.FromDateTime(dt);
				if (value is string s)
					return DateOnly.Parse(s, CultureInfo.InvariantCulture);
			}
			else if (toType == typeof(TimeOnly))
			{
				if (value is TimeSpan ts)
					return TimeOnly.FromTimeSpan(ts);
				if (value is DateTime dt)
					return TimeOnly.FromDateTime(dt);
				if (value is string s)
					return TimeOnly.Parse(s, CultureInfo.InvariantCulture);
			}

			return Convert.ChangeType(value, toType, CultureInfo.InvariantCulture);
		}
	}
}
