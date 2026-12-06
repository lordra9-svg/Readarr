using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class IgnoredDownloadServiceFixture : CoreTest<IgnoredDownloadService>
    {
        private static TrackedDownload GivenTrackedDownload(Author author, List<Book> books)
        {
            return new TrackedDownload
            {
                DownloadItem = new DownloadClientItem
                {
                    Title = "Unknown release",
                    DownloadId = "download-id",
                    DownloadClientInfo = new DownloadClientItemClientInfo
                    {
                        Id = 1,
                        Name = "Test Client",
                        Type = "Test",
                        Protocol = DownloadProtocol.Torrent
                    }
                },
                RemoteBook = new RemoteBook
                {
                    Author = author,
                    Books = books,
                    ParsedBookInfo = new ParsedBookInfo()
                }
            };
        }

        [Test]
        public void should_ignore_download_without_a_matched_author_or_books()
        {
            var trackedDownload = GivenTrackedDownload(null, new List<Book>());

            Subject.IgnoreDownload(trackedDownload).Should().BeTrue();

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<DownloadIgnoredEvent>(e =>
                      e.AuthorId == 0 &&
                      e.BookIds != null &&
                      e.BookIds.Count == 0)), Times.Once());
        }

        [Test]
        public void should_ignore_download_with_an_author_but_no_books()
        {
            var trackedDownload = GivenTrackedDownload(new Author { Id = 7 }, new List<Book>());

            Subject.IgnoreDownload(trackedDownload).Should().BeTrue();

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<DownloadIgnoredEvent>(e =>
                      e.AuthorId == 7 &&
                      e.BookIds.Count == 0)), Times.Once());
        }
    }
}
