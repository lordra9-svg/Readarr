using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Test.Common;

namespace NzbDrone.Common.Test.Cloud
{
    [TestFixture]
    public class ReadarrCloudRequestBuilderFixture : TestBase
    {
        [Test]
        public void metadata_should_point_at_the_maintained_rreading_glasses_instance()
        {
            var builder = new ReadarrCloudRequestBuilder();

            var request = builder.Metadata.Create()
                .SetSegment("route", "author/1")
                .Build();

            request.Url.ToString().Should().Be("https://api.bookinfo.pro/author/1");
        }
    }
}
