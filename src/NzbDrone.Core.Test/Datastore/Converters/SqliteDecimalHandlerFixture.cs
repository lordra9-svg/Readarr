using System;
using System.Data.SQLite;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Converters
{
    [TestFixture]
    public class SqliteDecimalHandlerFixture : CoreTest<SqliteDecimalHandler>
    {
        [TestCase(98L, 98)]
        [TestCase(42, 42)]
        [TestCase(42.5d, 42.5)]
        [TestCase(42.25f, 42.25)]
        [TestCase("42.5", 42.5)]
        public void should_parse_every_sqlite_storage_class(object value, decimal expected)
        {
            Subject.Parse(typeof(decimal), value).Should().Be(expected);
        }

        [Test]
        public void should_preserve_an_existing_decimal()
        {
            Subject.Parse(typeof(decimal), 12.75m).Should().Be(12.75m);
        }

        [Test]
        public void should_write_a_null_as_dbnull()
        {
            var parameter = new SQLiteParameter();

            Subject.SetValue(parameter, null);

            parameter.Value.Should().Be(DBNull.Value);
        }
    }

    [TestFixture]
    public class SqliteNullableDecimalHandlerFixture : CoreTest<SqliteNullableDecimalHandler>
    {
        [Test]
        public void should_return_null_for_dbnull()
        {
            Subject.Parse(typeof(decimal?), DBNull.Value).Should().BeNull();
        }

        [Test]
        public void should_parse_an_integral_value()
        {
            Subject.Parse(typeof(decimal?), 98L).Should().Be(98m);
        }
    }
}
