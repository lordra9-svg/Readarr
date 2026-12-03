using System;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore
{
    public class DatabaseFixture : DbTest
    {
        [Test]
        public void SingleOrDefault_should_return_null_on_empty_db()
        {
            Mocker.Resolve<IDatabase>()
                .OpenConnection().Query<Author>("SELECT * FROM \"Authors\"")
                .SingleOrDefault(c => c.CleanName == "SomeTitle")
                .Should()
                .BeNull();
        }

        [Test]
        public void vacuum()
        {
            Mocker.Resolve<IDatabase>().Vacuum();
        }

        [Test]
        public void postgres_should_not_contain_timestamp_without_timezone_columns()
        {
            if (Db.DatabaseType != DatabaseType.PostgreSQL)
            {
                return;
            }

            Mocker.Resolve<IDatabase>()
                .OpenConnection().Query("SELECT table_name, column_name, data_type FROM INFORMATION_SCHEMA.COLUMNS WHERE table_schema = 'public' AND data_type = 'timestamp without time zone'")
                .Should()
                .BeNullOrEmpty();
        }

        [Test]
        public void get_version()
        {
            Mocker.Resolve<IDatabase>().Version.Should().BeGreaterThan(new Version("3.0.0"));
        }

        [TestCase("17.10", "17.10")]
        [TestCase("17.10 - Percona Server for PostgreSQL 17.10.1", "17.10")]
        [TestCase("16.4 (Debian 16.4-1.pgdg120+2)", "16.4")]
        [TestCase("3.45.1", "3.45.1")]
        public void parse_server_version(string raw, string expected)
        {
            Database.ParseServerVersion(raw).Should().Be(new Version(expected));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("not a version")]
        public void parse_server_version_should_fall_back(string raw)
        {
            Database.ParseServerVersion(raw).Should().Be(new Version(0, 0));
        }
    }
}
