using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Http;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Goodreads;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Goodreads
{
    [TestFixture]
    public class GoodreadsSearchProxyRequestFixture : CoreTest<GoodreadsSearchProxy>
    {
        [Test]
        public void should_search_the_configured_metadata_provider()
        {
            var factory = new HttpRequestBuilder("https://metadata.example/{route}")
                .KeepAlive()
                .CreateFactory();

            Mocker.GetMock<IMetadataRequestBuilder>()
                  .Setup(s => s.GetRequestBuilder())
                  .Returns(factory);

            HttpRequest captured = null;

            Mocker.GetMock<ICachedHttpResponseService>()
                  .Setup(s => s.Get<List<SearchJsonResource>>(It.IsAny<HttpRequest>(), true, It.IsAny<TimeSpan>()))
                  .Callback<HttpRequest, bool, TimeSpan>((request, useCache, ttl) => captured = request)
                  .Returns((HttpRequest request, bool useCache, TimeSpan ttl) =>
                      new HttpResponse<List<SearchJsonResource>>(new HttpResponse(request, new HttpHeader(), "[]")));

            Subject.Search("stephen king");

            captured.Should().NotBeNull();
            captured.Url.ToString().Should().StartWith("https://metadata.example/search");
            captured.Url.Query.Should().Contain("q=stephen%20king");
        }
    }
}
