using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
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
            var alpha = Db.All<Book>().Single(book => book.Title == "Alpha");
            var metadataId = alpha.AuthorMetadataId;

            // Alpha has a second monitored fileless edition. The total must still count one book.
            Db.Insert(Builder<Edition>.CreateNew()
                .With(e => e.BookId = alpha.Id)
                .With(e => e.ForeignEditionId = "edition-alpha-2")
                .With(e => e.Title = "Alpha")
                .With(e => e.Monitored = true)
                .BuildNew());

            // A book with a monitored edition that has a file is not missing.
            var withFile = Db.Insert(Builder<Book>.CreateNew()
                .With(b => b.AuthorMetadataId = metadataId)
                .With(b => b.ForeignBookId = "book-with-file")
                .With(b => b.Title = "With File")
                .With(b => b.CleanTitle = "with-file")
                .With(b => b.TitleSlug = "with-file")
                .BuildNew());

            var fileEdition = Db.Insert(Builder<Edition>.CreateNew()
                .With(e => e.BookId = withFile.Id)
                .With(e => e.ForeignEditionId = "edition-with-file")
                .With(e => e.Title = "With File")
                .With(e => e.Monitored = true)
                .BuildNew());

            Db.Insert(Builder<BookFile>.CreateNew()
                .With(f => f.EditionId = fileEdition.Id)
                .With(f => f.Path = "/books/with-file.epub")
                .With(f => f.Quality = new QualityModel(Quality.EPUB))
                .BuildNew());

            // A book whose only edition is unmonitored is not missing.
            var unmonitored = Db.Insert(Builder<Book>.CreateNew()
                .With(b => b.AuthorMetadataId = metadataId)
                .With(b => b.ForeignBookId = "book-unmonitored")
                .With(b => b.Title = "Unmonitored")
                .With(b => b.CleanTitle = "unmonitored")
                .With(b => b.TitleSlug = "unmonitored")
                .BuildNew());

            Db.Insert(Builder<Edition>.CreateNew()
                .With(e => e.BookId = unmonitored.Id)
                .With(e => e.ForeignEditionId = "edition-unmonitored")
                .With(e => e.Title = "Unmonitored")
                .With(e => e.Monitored = false)
                .BuildNew());

            var result = Subject.BooksWithoutFiles(new PagingSpec<Book>
            {
                Page = 1,
                PageSize = 100,
                SortKey = "Books.Id",
                SortDirection = SortDirection.Ascending
            });

            result.TotalRecords.Should().Be(2);
            result.Records.Select(book => book.Id).Distinct().Should().HaveCount(2);
            result.Records.Select(book => book.Title).Distinct().Should().BeEquivalentTo(new[] { "Alpha", "Beta" });
        }
    }
}
