using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Kavita;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class KavitaFixture : CoreTest<Kavita>
    {
        [Test]
        public void should_send_the_bare_folder_path_on_book_file_delete()
        {
            var settings = new KavitaSettings
            {
                Notify = true,
                Host = "localhost",
                Port = 5000,
                ApiKey = "key"
            };

            Subject.Definition = new NotificationDefinition { Settings = settings };

            var message = new BookFileDeleteMessage
            {
                BookFile = new BookFile { Path = "/data/media/ebooks/J.K. Rowling/Book.epub" }
            };

            Subject.OnBookFileDelete(message);

            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.Notify(settings, "/data/media/ebooks/J.K. Rowling"), Times.Once());
        }
    }
}
