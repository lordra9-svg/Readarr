using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Test.Common;
using Readarr.Api.V1.Books;

namespace NzbDrone.Api.Test.Books
{
    [TestFixture]
    public class BookControllerAuthorIdFixture : TestBase<BookController>
    {
        [Test]
        public void should_use_existing_author_when_only_author_id_is_sent()
        {
            var author = new Author
            {
                Id = 381,
                Metadata = new AuthorMetadata
                {
                    ForeignAuthorId = "gr:1",
                    Name = "Terry Mancour"
                }
            };

            Mocker.GetMock<IAuthorService>()
                  .Setup(x => x.GetAuthor(381))
                  .Returns(author);

            var resource = new BookResource
            {
                ForeignBookId = "gr:2",
                AuthorId = 381
            };

            Subject.PopulateAuthorFromAuthorId(resource);

            resource.Author.Should().NotBeNull();
            resource.Author.Id.Should().Be(381);
            resource.Author.ForeignAuthorId.Should().Be("gr:1");
            resource.Author.AuthorName.Should().Be("Terry Mancour");
        }

        [Test]
        public void should_leave_author_alone_when_it_is_already_present()
        {
            var resource = new BookResource
            {
                AuthorId = 381,
                Author = new Readarr.Api.V1.Author.AuthorResource { Id = 381, ForeignAuthorId = "gr:1" }
            };

            Subject.PopulateAuthorFromAuthorId(resource);

            resource.Author.ForeignAuthorId.Should().Be("gr:1");
            Mocker.GetMock<IAuthorService>()
                  .Verify(x => x.GetAuthor(It.IsAny<int>()), Times.Never());
        }
    }
}
