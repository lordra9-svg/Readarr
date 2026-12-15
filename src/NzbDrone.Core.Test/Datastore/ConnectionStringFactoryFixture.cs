using Npgsql;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Datastore
{
    [TestFixture]
    public class ConnectionStringFactoryFixture : TestBase<ConnectionStringFactory>
    {
        [Test]
        public void postgres_connections_skip_the_pool_reset_but_stay_pooled()
        {
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(c => c.PostgresHost).Returns("postgres.local");
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(c => c.PostgresPort).Returns(5432);
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(c => c.PostgresUser).Returns("readarr");
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(c => c.PostgresPassword).Returns("secret");
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(c => c.PostgresMainDb).Returns("readarr-main");
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(c => c.PostgresLogDb).Returns("readarr-log");
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(c => c.PostgresCacheDb).Returns("readarr-cache");

            foreach (var connection in new[] { Subject.MainDbConnection, Subject.LogDbConnection, Subject.CacheDbConnection })
            {
                var builder = new NpgsqlConnectionStringBuilder(connection.ConnectionString);

                Assert.That(connection.DatabaseType, Is.EqualTo(DatabaseType.PostgreSQL));
                Assert.That(builder.NoResetOnClose, Is.True);
                Assert.That(builder.Pooling, Is.True);
            }
        }
    }
}
