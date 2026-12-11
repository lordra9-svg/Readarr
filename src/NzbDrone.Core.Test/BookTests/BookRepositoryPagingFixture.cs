using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class BookRepositoryPagingFixture : DbTest<BookRepository, Book>
    {
        [SetUp]
        public void Setup()
        {
            var metadata = Db.Insert(Builder<AuthorMetadata>.CreateNew()
                .With(m => m.ForeignAuthorId = "author-1")
                .With(m => m.Name = "Paging Author")
                .BuildNew());

            var author = Builder<Author>.CreateNew()
                .With(a => a.AuthorMetadataId = metadata.Id)
                .With(a => a.ForeignAuthorId = "author-1")
                .With(a => a.Name = "Paging Author")
                .BuildNew();

            Db.Insert(author);

            foreach (var (title, slug) in new[] { ("Beta", "beta"), ("Alpha", "alpha") })
            {
                var book = Builder<Book>.CreateNew()
                    .With(b => b.AuthorMetadataId = metadata.Id)
                    .With(b => b.ForeignBookId = $"book-{slug}")
                    .With(b => b.Title = title)
                    .With(b => b.CleanTitle = slug)
                    .With(b => b.TitleSlug = slug)
                    .BuildNew();

                Db.Insert(book);

                var edition = Builder<Edition>.CreateNew()
                    .With(e => e.BookId = book.Id)
                    .With(e => e.ForeignEditionId = $"edition-{slug}")
                    .With(e => e.Title = title)
                    .With(e => e.Monitored = true)
                    .BuildNew();

                Db.Insert(edition);
            }
        }

        [Test]
        public void should_page_books_with_author_and_monitored_edition()
        {
            var page = Subject.GetPaged(new PagingSpec<Book>
            {
                Page = 1,
                PageSize = 1,
                SortKey = "Title",
                SortDirection = SortDirection.Ascending
            });

            page.TotalRecords.Should().Be(2);
            page.Records.Should().ContainSingle();
            page.Records[0].Title.Should().Be("Alpha");
            page.Records[0].Author.Should().NotBeNull();
            page.Records[0].Author.Value.Name.Should().Be("Paging Author");
            page.Records[0].Editions.Value.Should().ContainSingle();
            page.Records[0].Editions.Value[0].Monitored.Should().BeTrue();
        }

        [Test]
        public void books_without_files_total_should_match_the_distinct_books_listed()
        {
            var spec = new PagingSpec<Book>
            {
                Page = 1,
                PageSize = 100,
                SortKey = "Books.Id",
                SortDirection = SortDirection.Ascending
            };

            var result = Subject.BooksWithoutFiles(spec);

            result.Records.Should().NotBeEmpty();
            result.TotalRecords.Should().Be(result.Records.Select(book => book.Id).Distinct().Count());
        }
    }
}
