using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.BookImport.Identification;
using NzbDrone.Core.MediaFiles.BookImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.TrackImport.Specifications
{
    [TestFixture]
    public class CloseBookMatchSpecificationFixture : CoreTest<CloseBookMatchSpecification>
    {
        [TestCase(80, 0.15, true)]
        [TestCase(80, 0.25, false)]
        [TestCase(90, 0.05, true)]
        [TestCase(90, 0.15, false)]
        [TestCase(50, 0.45, true)]
        [TestCase(50, 0.55, false)]
        public void should_use_configured_minimum_match(int percent, double distance, bool accepted)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(c => c.BookImportMinimumMatchPercent)
                  .Returns(percent);

            var item = new LocalEdition
            {
                NewDownload = true,
                Distance = new Distance()
            };

            item.Distance.Add("book", distance);

            Subject.IsSatisfiedBy(item, null).Accepted.Should().Be(accepted);
        }
    }
}
