using System;
using System.Data;
using System.Globalization;
using Dapper;

namespace NzbDrone.Core.Datastore
{
    // SQLite's NUMERIC affinity stores an integral decimal as INTEGER and a fractional one as
    // REAL. Dapper compiles one deserializer per type from the first row it reads, so a column
    // containing both classes throws for the other class. Parsing every representation here
    // makes the read independent of which row came first.
    public class SqliteDecimalHandler : SqlMapper.ITypeHandler
    {
        public void SetValue(IDbDataParameter parameter, object value)
        {
            // Leave the write path to the provider so existing storage classes are preserved.
            parameter.Value = value ?? DBNull.Value;
        }

        public object Parse(Type destinationType, object value)
        {
            switch (value)
            {
                case decimal val:
                    return val;
                case long val:
                    return (decimal)val;
                case int val:
                    return (decimal)val;
                case double val:
                    return (decimal)val;
                case float val:
                    return (decimal)val;
                case string val when decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed):
                    return parsed;
                default:
                    return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }
        }
    }

    public class SqliteNullableDecimalHandler : SqlMapper.ITypeHandler
    {
        private readonly SqliteDecimalHandler _inner = new SqliteDecimalHandler();

        public void SetValue(IDbDataParameter parameter, object value)
        {
            _inner.SetValue(parameter, value);
        }

        public object Parse(Type destinationType, object value)
        {
            if (value == null || value is DBNull)
            {
                return null;
            }

            return _inner.Parse(typeof(decimal), value);
        }
    }
}
