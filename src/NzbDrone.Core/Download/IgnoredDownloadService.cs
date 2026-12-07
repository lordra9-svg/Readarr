using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Books;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Download
{
    public interface IIgnoredDownloadService
    {
        bool IgnoreDownload(TrackedDownload trackedDownload);
    }

    public class IgnoredDownloadService : IIgnoredDownloadService
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public IgnoredDownloadService(IEventAggregator eventAggregator,
                                      Logger logger)
        {
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public bool IgnoreDownload(TrackedDownload trackedDownload)
        {
            var author = trackedDownload.RemoteBook?.Author;
            var books = trackedDownload.RemoteBook?.Books ?? new List<Book>();

            if (author == null || !books.Any())
            {
                // Failed matches still need to be dismissible without deleting their files.
                _logger.Debug("Ignoring download without a matched author/book: {0}", trackedDownload.DownloadItem?.Title);
            }

            var downloadIgnoredEvent = new DownloadIgnoredEvent
            {
                AuthorId = author?.Id ?? 0,
                BookIds = books.Select(e => e.Id).Where(id => id > 0).ToList(),
                Quality = trackedDownload.RemoteBook?.ParsedBookInfo?.Quality,
                SourceTitle = trackedDownload.DownloadItem.Title,
                DownloadClientInfo = trackedDownload.DownloadItem.DownloadClientInfo,
                DownloadId = trackedDownload.DownloadItem.DownloadId,
                TrackedDownload = trackedDownload,
                Message = "Manually ignored"
            };

            _eventAggregator.PublishEvent(downloadIgnoredEvent);
            return true;
        }
    }
}
