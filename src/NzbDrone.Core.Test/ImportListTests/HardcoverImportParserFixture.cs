using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Hardcover;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class HardcoverImportParserFixture : TestBase
    {
        [Test]
        public void should_parse_books_from_lists_and_reading_statuses()
        {
            const string json = @"{
                ""data"": {
                    ""users"": [{
                        ""lists"": [{
                            ""list_books"": [{
                                ""book"": {
                                    ""id"": 1,
                                    ""title"": ""Book One"",
                                    ""contributions"": [{ ""author"": { ""id"": 9, ""name"": ""Author One"" } }]
                                }
                            }]
                        }],
                        ""user_books"": [{
                            ""book"": {
                                ""id"": 2,
                                ""title"": ""Book Two"",
                                ""contributions"": [{ ""author"": { ""id"": 10, ""name"": ""Author Two"" } }]
                            }
                        }]
                    }]
                }
            }";

            var request = new HttpRequest("https://api.hardcover.app/v1/graphql");
            var response = new HttpResponse(request, new HttpHeader { ContentType = "application/json" }, json);
            var parser = new HardcoverImportParser();

            var items = parser.ParseResponse(new ImportListResponse(new ImportListRequest(request), response));

            items.Should().HaveCount(2);
            items.Select(x => x.Book).Should().Contain(new[] { "Book One", "Book Two" });
            items.Select(x => x.Author).Should().Contain(new[] { "Author One", "Author Two" });
            items.First(x => x.Book == "Book One").BookGoodreadsId.Should().Be("1");
            items.First(x => x.Book == "Book Two").AuthorGoodreadsId.Should().Be("10");
        }
    }
}
