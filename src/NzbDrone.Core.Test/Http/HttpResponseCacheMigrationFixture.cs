using System;
using System.Data.SQLite;
using System.IO;
using Dapper;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Test.Http
{
    [TestFixture]
    public class HttpResponseCacheMigrationFixture
    {
        [Test]
        public void cache_migration_keeps_the_highest_id_per_url_and_prevents_duplicates()
        {
            var folder = Path.Combine(Path.GetTempPath(), "http-cache-migration-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var dbPath = Path.Combine(folder, "cache.db");
            var connectionString = new SQLiteConnectionStringBuilder { DataSource = dbPath, Pooling = false }.ConnectionString;
            const string insert = @"INSERT INTO ""HttpResponse"" (""Url"", ""LastRefresh"", ""Expiry"", ""Value"", ""StatusCode"")
                                   VALUES (@url, @stamp, @stamp, @value, 200)";

            try
            {
                AssemblyLoader.RegisterSQLiteResolver();
                var controller = new MigrationController(LogManager.GetCurrentClassLogger(), null);
                controller.Migrate(connectionString, new MigrationContext(MigrationType.Cache, 40), DatabaseType.SQLite);

                var now = DateTime.UtcNow;
                using (var connection = new SQLiteConnection(connectionString))
                {
                    connection.Open();
                    connection.Execute(insert, new { url = "a", stamp = now, value = "lower id" });
                    connection.Execute(insert, new { url = "b", stamp = now, value = "single" });
                    connection.Execute(insert, new { url = "a", stamp = now.AddDays(-1), value = "higher id" });
                }

                controller.Migrate(connectionString, new MigrationContext(MigrationType.Cache), DatabaseType.SQLite);

                using (var connection = new SQLiteConnection(connectionString))
                {
                    connection.Open();
                    Assert.That(connection.ExecuteScalar<long>(@"SELECT COUNT(*) FROM ""HttpResponse"""), Is.EqualTo(2));
                    Assert.That(connection.Query<string>(@"SELECT ""Value"" FROM ""HttpResponse"" WHERE ""Url"" IN ('a', 'b') ORDER BY ""Url"""),
                        Is.EqualTo(new[] { "higher id", "single" }));
                    Assert.Throws<SQLiteException>(() => connection.Execute(insert, new { url = "a", stamp = now, value = "duplicate" }));
                }
            }
            finally
            {
                SQLiteConnection.ClearAllPools();
                Directory.Delete(folder, true);
            }
        }
    }
}
