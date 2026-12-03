using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Goodreads;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Goodreads;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class GoodreadsSeriesImportListFixture : CoreTest<GoodreadsSeriesImportList>
    {
        private const int SeriesId = 123;

        [SetUp]
        public void Setup()
        {
            Subject.Definition = new ImportListDefinition
            {
                Id = 1,
                Name = "Test Series",
                Settings = new GoodreadsSeriesImportListSettings { SeriesId = SeriesId }
            };
        }

        private static SeriesResource CreateSeries(params (long WorkId, string Title)[] works)
        {
            var seriesWorks = new XElement(
                "series_works",
                works.Select(work =>
                    new XElement(
                        "series_work",
                        new XElement(
                            "work",
                            new XElement("id", work.WorkId),
                            new XElement("original_title", work.Title),
                            new XElement(
                                "best_book",
                                new XElement("id", work.WorkId * 10),
                                new XElement(
                                    "author",
                                    new XElement("id", 99),
                                    new XElement("name", "Test Author")))))));

            var element = new XElement(
                "series",
                new XElement("id", SeriesId),
                new XElement("title", "Test Series"),
                seriesWorks);

            var resource = new ShowSeriesResource();
            resource.Parse(element);

            return resource.Series;
        }

        [Test]
        public void should_fetch_all_pages_until_empty()
        {
            var page1 = CreateSeries((1, "Book One"), (2, "Book Two"));
            var page2 = CreateSeries((3, "Book Three"));
            var empty = CreateSeries();

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(SeriesId, 1, It.IsAny<bool>()))
                  .Returns(page1);
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(SeriesId, 2, It.IsAny<bool>()))
                  .Returns(page2);
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(SeriesId, 3, It.IsAny<bool>()))
                  .Returns(empty);

            var result = Subject.Fetch();

            result.Should().HaveCount(3);
            result.Select(x => x.Book).Should().Contain(new[] { "Book One", "Book Two", "Book Three" });

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Verify(s => s.GetSeriesInfo(SeriesId, 3, It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_stop_when_a_page_adds_no_new_works()
        {
            var page = CreateSeries((1, "Book One"));

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(SeriesId, It.IsAny<int>(), It.IsAny<bool>()))
                  .Returns(page);

            var result = Subject.Fetch();

            result.Should().HaveCount(1);

            // Page 1 adds the work, page 2 repeats it, so page 3 must not be requested.
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Verify(s => s.GetSeriesInfo(SeriesId, 2, It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Verify(s => s.GetSeriesInfo(SeriesId, 3, It.IsAny<bool>()), Times.Never());
        }
    }
}
