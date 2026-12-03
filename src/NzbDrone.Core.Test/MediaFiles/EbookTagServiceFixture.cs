using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using VersOne.Epub.Schema;

namespace NzbDrone.Core.Test.MediaFiles.AudioTagServiceFixture
{
    [TestFixture]
    public class EbookTagServiceFixture : CoreTest<EBookTagService>
    {
        [Test]
        public void should_prefer_isbn13()
        {
            var ids = Builder<EpubMetadataIdentifier>
                .CreateListOfSize(2)
                .TheFirst(1)
                .With(x => x.Identifier = "4087738574")
                .TheNext(1)
                .With(x => x.Identifier = "9781455546176")
                .Build()
                .ToList();

            Subject.GetIsbn(ids).Should().Be("9781455546176");
        }

        [Test]
        public void should_strip_scheme_prefix_from_asin()
        {
            var ids = new List<EpubMetadataIdentifier>
            {
                new EpubMetadataIdentifier { Scheme = "MOBI-ASIN", Identifier = "mobi-asin:B00TEST123" }
            };

            Subject.GetAsin(ids).Should().Be("B00TEST123");
        }

        [Test]
        public void should_fall_back_to_bare_asin_identifier()
        {
            var ids = new List<EpubMetadataIdentifier>
            {
                new EpubMetadataIdentifier { Scheme = "calibre", Identifier = "asin:B00TEST456" }
            };

            Subject.GetAsin(ids).Should().Be("B00TEST456");
        }

        [Test]
        public void should_return_null_when_no_asin_identifiers()
        {
            Subject.GetAsin(null).Should().BeNull();
        }
    }
}
