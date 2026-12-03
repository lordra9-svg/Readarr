using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Download.Clients.QBittorrent;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.QBittorrentTests
{
    [TestFixture]
    public class QBittorrentProxyV2Fixture : CoreTest<QBittorrentProxyV2>
    {
        private QBittorrentSettings _settings;

        [SetUp]
        public void Setup()
        {
            _settings = new QBittorrentSettings
            {
                Host = "localhost",
                Port = 8080,
                ApiKey = "api-key",
                InitialState = (int)QBittorrentState.ForceStart
            };
        }

        private static HttpException Conflict()
        {
            var request = new HttpRequest("http://localhost/api/v2/torrents/add");
            var response = new HttpResponse(request, new HttpHeader(), string.Empty, HttpStatusCode.Conflict);

            return new HttpException(request, response);
        }

        [Test]
        public void should_treat_conflict_as_success_when_adding_from_url()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Throws(Conflict());

            Subject.Invoking(s => s.AddTorrentFromUrl("magnet:?xt=urn:btih:abc", null, _settings))
                   .Should().NotThrow();
        }

        [Test]
        public void should_treat_conflict_as_success_when_adding_from_file()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Throws(Conflict());

            Subject.Invoking(s => s.AddTorrentFromFile("book.torrent", new byte[] { 1, 2, 3 }, null, _settings))
                   .Should().NotThrow();
        }

        [Test]
        public void should_still_throw_for_other_http_errors()
        {
            var request = new HttpRequest("http://localhost/api/v2/torrents/add");
            var response = new HttpResponse(request, new HttpHeader(), string.Empty, HttpStatusCode.InternalServerError);

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Throws(new HttpException(request, response));

            Subject.Invoking(s => s.AddTorrentFromUrl("magnet:?xt=urn:btih:abc", null, _settings))
                   .Should().Throw<DownloadClientException>();
        }

        [Test]
        public void should_still_throw_when_qbittorrent_reports_fails()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "Fails."));

            Subject.Invoking(s => s.AddTorrentFromUrl("magnet:?xt=urn:btih:abc", null, _settings))
                   .Should().Throw<DownloadClientException>();
        }
    }
}
