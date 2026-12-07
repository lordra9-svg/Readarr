using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.OpenLibrary;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.OpenLibrary
{
    [TestFixture]
    public class OpenLibraryProxyFixture : CoreTest<OpenLibraryProxy>
    {
        private const string SearchJson = @"{
            ""docs"": [
                {
                    ""key"": ""/works/OL893415W"",
                    ""title"": ""Dune"",
                    ""author_name"": [""Frank Herbert""],
                    ""author_key"": [""OL79034A""],
                    ""first_publish_year"": 1965,
                    ""cover_i"": 12345,
                    ""isbn"": [""9780441013593""],
                    ""subject"": [""Science fiction""]
                }
            ]
        }";

        private const string AuthorJson = @"{
            ""key"": ""/authors/OL79034A"",
            ""name"": ""Frank Herbert"",
            ""bio"": ""American science fiction author."",
            ""photos"": [67890]
        }";

        private const string WorksJson = @"{
            ""entries"": [
                {
                    ""key"": ""/works/OL893415W"",
                    ""title"": ""Dune"",
                    ""first_publish_date"": ""1965"",
                    ""covers"": [12345],
                    ""subjects"": [""Science fiction""]
                }
            ]
        }";

        private const string WorkJson = @"{
            ""key"": ""/works/OL893415W"",
            ""title"": ""Dune"",
            ""first_publish_date"": ""1965"",
            ""covers"": [12345],
            ""subjects"": [""Science fiction""],
            ""authors"": [{ ""author"": { ""key"": ""/authors/OL79034A"" } }]
        }";

        private const string EditionsJson = @"{
            ""entries"": [
                {
                    ""key"": ""/books/OL7353617M"",
                    ""title"": ""Dune"",
                    ""publishers"": [""Ace""],
                    ""number_of_pages"": 528,
                    ""isbn_13"": [""9780441013593""],
                    ""languages"": [{ ""key"": ""/languages/eng"" }],
                    ""covers"": [12345]
                }
            ]
        }";

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(c => c.OpenLibraryUrl)
                  .Returns("https://openlibrary.org");

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Get(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(request =>
                  {
                      var url = request.Url.FullUri;

                      if (url.Contains("/search.json"))
                      {
                          return new HttpResponse(request, new HttpHeader(), SearchJson, HttpStatusCode.OK);
                      }

                      if (url.Contains("/authors/") && url.Contains("/works.json"))
                      {
                          return new HttpResponse(request, new HttpHeader(), WorksJson, HttpStatusCode.OK);
                      }

                      if (url.Contains("/authors/"))
                      {
                          return new HttpResponse(request, new HttpHeader(), AuthorJson, HttpStatusCode.OK);
                      }

                      if (url.Contains("/editions.json"))
                      {
                          return new HttpResponse(request, new HttpHeader(), EditionsJson, HttpStatusCode.OK);
                      }

                      return new HttpResponse(request, new HttpHeader(), WorkJson, HttpStatusCode.OK);
                  });
        }

        [Test]
        public void should_search_books()
        {
            var results = Subject.SearchBooks("dune");

            results.Should().ContainSingle();
            results[0].ForeignBookId.Should().Be("openlibrary:work:OL893415W");
            results[0].Title.Should().Be("Dune");
            results[0].Author.Value.Name.Should().Be("Frank Herbert");
            results[0].Editions.Value.Single().Isbn13.Should().Be("9780441013593");
            results[0].Editions.Value.Single().Images.Should().ContainSingle(x => x.CoverType == MediaCoverTypes.Cover);
        }

        [Test]
        public void should_get_author_with_works()
        {
            var author = Subject.GetAuthor("openlibrary:author:OL79034A");

            author.ForeignAuthorId.Should().Be("openlibrary:author:OL79034A");
            author.Name.Should().Be("Frank Herbert");
            author.Books.Value.Should().ContainSingle();
            author.Books.Value[0].ForeignBookId.Should().Be("openlibrary:work:OL893415W");
            author.Metadata.Value.Images.Should().ContainSingle();
        }

        [Test]
        public void should_get_book_with_author_and_editions()
        {
            var result = Subject.GetBook("openlibrary:work:OL893415W");

            result.Item1.Should().Be("openlibrary:author:OL79034A");
            result.Item2.ForeignBookId.Should().Be("openlibrary:work:OL893415W");
            result.Item2.Title.Should().Be("Dune");
            result.Item2.Author.Value.Name.Should().Be("Frank Herbert");
            result.Item2.Editions.Value.Should().ContainSingle();
            result.Item3.Should().ContainSingle();
        }
    }
}
