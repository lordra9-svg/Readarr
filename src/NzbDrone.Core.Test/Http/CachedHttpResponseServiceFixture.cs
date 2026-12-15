using System;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Http;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Http
{
    [TestFixture]
    public class CachedHttpResponseServiceFixture : TestBase<CachedHttpResponseService>
    {
        private const string Url = "https://example.test/books.json";
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            _request = new HttpRequest(Url);
        }

        [Test]
        public void should_store_new_response_with_upsert_by_url()
        {
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Setup(r => r.FindByUrl(Url))
                  .Returns((CachedHttpResponse)null);
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Get(_request))
                  .Returns(new HttpResponse(_request, new HttpHeader(), "fresh body"));

            var response = Subject.Get(_request, true, TimeSpan.FromMinutes(5));

            response.Content.Should().Be("fresh body");
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Verify(r => r.UpsertByUrl(It.Is<CachedHttpResponse>(c =>
                      c.Url == Url &&
                      c.Value == "fresh body" &&
                      c.StatusCode == (int)HttpStatusCode.OK &&
                      c.Expiry > DateTime.UtcNow)),
                      Times.Once());
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Verify(r => r.Upsert(It.IsAny<CachedHttpResponse>()), Times.Never());
        }

        [Test]
        public void should_return_unexpired_cached_response_without_http_call()
        {
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Setup(r => r.FindByUrl(Url))
                  .Returns(new CachedHttpResponse
                  {
                      Url = Url,
                      Value = "cached body",
                      StatusCode = (int)HttpStatusCode.OK,
                      Expiry = DateTime.UtcNow.AddMinutes(5)
                  });

            var response = Subject.Get(_request, true, TimeSpan.FromMinutes(5));

            response.Content.Should().Be("cached body");
            Mocker.GetMock<IHttpClient>()
                  .Verify(c => c.Get(It.IsAny<HttpRequest>()), Times.Never());
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Verify(r => r.UpsertByUrl(It.IsAny<CachedHttpResponse>()), Times.Never());
        }

        [Test]
        public void should_refresh_expired_cached_response_through_upsert_by_url()
        {
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Setup(r => r.FindByUrl(Url))
                  .Returns(new CachedHttpResponse
                  {
                      Id = 12,
                      Url = Url,
                      Value = "old body",
                      StatusCode = (int)HttpStatusCode.OK,
                      Expiry = DateTime.UtcNow.AddMinutes(-5)
                  });
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Get(_request))
                  .Returns(new HttpResponse(_request, new HttpHeader(), "updated body"));

            var response = Subject.Get(_request, true, TimeSpan.FromMinutes(5));

            response.Content.Should().Be("updated body");
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Verify(r => r.UpsertByUrl(It.Is<CachedHttpResponse>(c =>
                      c.Url == Url &&
                      c.Value == "updated body" &&
                      c.Expiry > DateTime.UtcNow)),
                      Times.Once());
            Mocker.GetMock<ICachedHttpResponseRepository>()
                  .Verify(r => r.Upsert(It.IsAny<CachedHttpResponse>()), Times.Never());
        }
    }
}
