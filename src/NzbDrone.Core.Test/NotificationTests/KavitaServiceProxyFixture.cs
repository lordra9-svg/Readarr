using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Notifications.Kavita;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class KavitaServiceProxyFixture : CoreTest<KavitaServiceProxy>
    {
        [Test]
        public void should_send_the_folder_path_without_doubling_slashes()
        {
            HttpRequest captured = null;

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Post(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => captured = r)
                  .Returns((HttpRequest r) => new HttpResponse(r, new HttpHeader(), string.Empty));

            var settings = new KavitaSettings
            {
                Host = "localhost",
                Port = 5000,
                ApiKey = "key"
            };

            Subject.Notify(settings, "/data/media/ebooks/J.K. Rowling");

            captured.Should().NotBeNull();

            var json = Encoding.UTF8.GetString(captured.ContentData);

            json.Should().Contain("/data/media/ebooks/J.K. Rowling");
            json.Should().NotContain("//");
            json.Should().NotContain("Readarr -");
        }
    }
}
