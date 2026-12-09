using System.Text;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Core.Test.Common
{
    [TestFixture]
    public class FluentTruncateFixture
    {
        [Test]
        public void should_not_split_a_surrogate_pair_after_a_lone_low_surrogate()
        {
            var value = "\uDE00😀x";

            var result = value.Truncate(6);

            result.Should().Be("\uDE00");
            Encoding.UTF8.GetByteCount(result).Should().BeLessOrEqualTo(6);
        }

        [Test]
        public void should_keep_a_valid_surrogate_pair_whole_or_drop_it()
        {
            var value = "ab😀cd";

            value.Truncate(5).Should().Be("ab");
            value.Truncate(6).Should().Be("ab😀");
        }

        [Test]
        public void should_return_short_string_unchanged()
        {
            "abc".Truncate(10).Should().Be("abc");
        }
    }
}
