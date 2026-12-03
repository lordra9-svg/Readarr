using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class CalibreProxyFixture : CoreTest<CalibreProxy>
    {
        [TestCase("book.epub", "epub")]
        [TestCase("book.EPUB", "EPUB")]
        [TestCase("book.azw3", "azw3")]
        public void should_send_extension_without_leading_dot(string path, string expected)
        {
            CalibreProxy.GetFormatExtension(path).Should().Be(expected);
        }

        [Test]
        public async Task conversion_status_should_use_post()
        {
            var settings = new CalibreSettings
            {
                Host = "localhost",
                Port = 8080,
                Library = "CalibreLibrary"
            };

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Post<CalibreConversionStatus>(It.IsAny<HttpRequest>()))
                  .Returns((HttpRequest request) => new HttpResponse<CalibreConversionStatus>(
                      new HttpResponse(request, new HttpHeader(), "{\"Running\":false,\"Ok\":true}")));

            var method = typeof(CalibreProxy).GetMethod("PollConvertStatus", BindingFlags.NonPublic | BindingFlags.Instance);

            await (Task)method.Invoke(Subject, new object[] { 1L, settings });

            Mocker.GetMock<IHttpClient>()
                  .Verify(c => c.Post<CalibreConversionStatus>(It.IsAny<HttpRequest>()), Times.Once());
            Mocker.GetMock<IHttpClient>()
                  .Verify(c => c.Get<CalibreConversionStatus>(It.IsAny<HttpRequest>()), Times.Never());
        }
    }
}
