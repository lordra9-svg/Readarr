using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.BookInfo;
using NzbDrone.Core.MetadataSource.OpenLibrary;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.OpenLibrary
{
    [TestFixture]
    public class BookInfoProxyOpenLibraryFixture : CoreTest<BookInfoProxy>
    {
        private readonly Book _book = new Book { ForeignBookId = "openlibrary:work:OL1W", Title = "Dune" };

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(c => c.MetadataProvider)
                  .Returns("openlibrary");

            Mocker.GetMock<IOpenLibraryProxy>()
                  .Setup(x => x.SearchBooks(It.IsAny<string>()))
                  .Returns(new List<Book> { _book });
        }

        [Test]
        public void should_route_book_search_to_openlibrary()
        {
            Subject.SearchForNewBook("Dune", "Frank Herbert").Should().ContainSingle().Which.Should().Be(_book);
        }

        [Test]
        public void should_route_author_search_to_openlibrary()
        {
            var author = new Author { Metadata = new AuthorMetadata { ForeignAuthorId = "openlibrary:author:OL2A", Name = "Frank Herbert" } };
            Mocker.GetMock<IOpenLibraryProxy>()
                  .Setup(x => x.SearchAuthors(It.IsAny<string>()))
                  .Returns(new List<Author> { author });

            Subject.SearchForNewAuthor("Frank Herbert").Should().ContainSingle().Which.Should().Be(author);
        }
    }
}
