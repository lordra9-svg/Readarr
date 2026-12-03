using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.BookInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Goodreads
{
    [TestFixture]
    public class BookInfoProxyEditionFixture : CoreTest<BookInfoProxy>
    {
        [Test]
        public void should_prefer_provider_edition_over_more_popular_edition()
        {
            const string response = @"{
                ""ForeignId"": 88639,
                ""Title"": ""The Hunger Games"",
                ""BestBookId"": 1589497,
                ""Authors"": [{ ""ForeignId"": 4980, ""Name"": ""Suzanne Collins"" }],
                ""Books"": [
                    { ""ForeignId"": 71082, ""Title"": ""The Hunger Games Special Edition Boxset"", ""RatingCount"": 1000, ""AverageRating"": 5 },
                    { ""ForeignId"": 1589497, ""Title"": ""The Hunger Games"", ""RatingCount"": 1, ""AverageRating"": 4 }
                ]
            }";

            var factory = new HttpRequestBuilder("https://metadata.example/{route}")
                .CreateFactory();

            Mocker.GetMock<IMetadataRequestBuilder>()
                  .Setup(s => s.GetRequestBuilder())
                  .Returns(factory);

            Mocker.GetMock<IHttpClient>()
                  .Setup(x => x.Get(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(request => new HttpResponse(request, new HttpHeader(), response));

            var book = Subject.GetBookInfo("88639").Item2;

            book.Editions.Value.Where(x => x.Monitored).Should().ContainSingle()
                .Which.ForeignEditionId.Should().Be("1589497");
        }
    }
}
