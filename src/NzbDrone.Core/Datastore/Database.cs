using System;
using System.Data;
using System.Data.SQLite;
using System.Text.RegularExpressions;
using Dapper;
using NLog;
using NzbDrone.Common.Instrumentation;

namespace NzbDrone.Core.Datastore
{
    public interface IDatabase
    {
        IDbConnection OpenConnection();
        Version Version { get; }
        int Migration { get; }
        DatabaseType DatabaseType { get; }
        void Vacuum();
    }

    public class Database : IDatabase
    {
        private readonly string _databaseName;
        private readonly Func<IDbConnection> _datamapperFactory;

        private readonly Logger _logger = NzbDroneLogger.GetLogger(typeof(Database));

        public Database(string databaseName, Func<IDbConnection> datamapperFactory)
        {
            _databaseName = databaseName;
            _datamapperFactory = datamapperFactory;
        }

        public IDbConnection OpenConnection()
        {
            return _datamapperFactory();
        }

        public DatabaseType DatabaseType
        {
            get
            {
                using (var db = _datamapperFactory())
                {
                    return db is SQLiteConnection ? DatabaseType.SQLite : DatabaseType.PostgreSQL;
                }
            }
        }

        public Version Version
        {
            get
            {
                using (var db = _datamapperFactory())
                {
                    string version;

                    try
                    {
                        version = db.QueryFirstOrDefault<string>("SHOW server_version");

                        // Postgres can return extra info after the version number, ignore this
                        version = Regex.Replace(version ?? string.Empty, @"\(.*?\)", "");
                    }
                    catch
                    {
                        version = db.QueryFirstOrDefault<string>("SELECT sqlite_version()");
                    }

                    return ParseServerVersion(version);
                }
            }
        }

        public static Version ParseServerVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
            {
                return new Version(0, 0);
            }

            // Some distributions (for example Percona) append vendor text:
            // "17.10 - Percona Server for PostgreSQL 17.10.1".
            var match = Regex.Match(version, @"\d+(?:\.\d+){1,3}");

            return match.Success ? new Version(match.Value) : new Version(0, 0);
        }

        public int Migration
        {
            get
            {
                using (var db = _datamapperFactory())
                {
                    return db.QueryFirstOrDefault<int>("SELECT \"Version\" from \"VersionInfo\" ORDER BY \"Version\" DESC LIMIT 1");
                }
            }
        }

        public void Vacuum()
        {
            try
            {
                _logger.Info("Vacuuming {0} database", _databaseName);
                using (var db = _datamapperFactory())
                {
                    db.Execute("Vacuum;");
                }

                _logger.Info("{0} database compressed", _databaseName);
            }
            catch (Exception e)
            {
                _logger.Error(e, "An Error occurred while vacuuming database.");
            }
        }
    }

    public enum DatabaseType
    {
        SQLite,
        PostgreSQL
    }
}
