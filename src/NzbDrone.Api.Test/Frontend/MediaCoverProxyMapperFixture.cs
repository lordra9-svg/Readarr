using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;
using NzbDrone.Core.MediaCover;
using NzbDrone.Test.Common;
using Readarr.Http.Frontend.Mappers;

namespace NzbDrone.Api.Test.Frontend
{
    [TestFixture]
    public class MediaCoverProxyMapperFixture : TestBase
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IMediaCoverProxy>()
                  .Setup(s => s.GetImage("hash"))
                  .Returns(new byte[] { 1, 2, 3 });
        }

        [TestCase("/MediaCoverProxy/hash/cover.jpeg")]
        [TestCase("/MediaCoverProxy/hash/cover.JPEG")]
        [TestCase("/MediaCoverProxy/hash/cover.jpg")]
        [TestCase("/MediaCoverProxy/hash/cover.png")]
        [TestCase("/MediaCoverProxy/hash/cover.gif")]
        public void should_serve_supported_image_extensions(string url)
        {
            var subject = new MediaCoverProxyMapper(Mocker.GetMock<IMediaCoverProxy>().Object);

            subject.GetResponse(url).Should().BeOfType<FileContentResult>();
        }

        [TestCase("/MediaCoverProxy/hash/cover.webp")]
        [TestCase("/MediaCoverProxy/hash/cover.jpeg.txt")]
        [TestCase("/MediaCoverProxy/hash/cover")]
        public void should_return_not_found_for_unsupported_extensions(string url)
        {
            var subject = new MediaCoverProxyMapper(Mocker.GetMock<IMediaCoverProxy>().Object);

            var result = subject.GetResponse(url).Should().BeOfType<StatusCodeResult>().Subject;

            result.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        }

        [Test]
        public void should_not_register_literal_null_urls()
        {
            var subject = Mocker.Resolve<MediaCoverProxy>();

            subject.RegisterUrl("null").Should().BeNull();
            subject.RegisterUrl("NULL").Should().BeNull();
        }
    }
}
