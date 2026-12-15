using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(041)]
    public class unique_http_response_url : NzbDroneMigrationBase
    {
        protected override void CacheDbUpgrade()
        {
            // Concurrent misses could insert multiple responses for one URL. Keep the last insert.
            Execute.Sql(@"
                DELETE FROM ""HttpResponse""
                WHERE EXISTS (
                    SELECT 1 FROM ""HttpResponse"" newer
                    WHERE newer.""Url"" = ""HttpResponse"".""Url"" AND newer.""Id"" > ""HttpResponse"".""Id""
                )
                ");

            Delete.Index("IX_HttpResponse_Url").OnTable("HttpResponse");
            Create.Index("IX_HttpResponse_Url").OnTable("HttpResponse").OnColumn("Url").Ascending().WithOptions().Unique();
        }
    }
}
