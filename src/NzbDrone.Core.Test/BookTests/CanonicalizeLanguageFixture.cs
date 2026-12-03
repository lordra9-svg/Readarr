using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class CanonicalizeLanguageFixture : TestBase
    {
        [TestCase("eng", "eng")]
        [TestCase("en", "eng")]
        [TestCase("en-US", "eng")]
        [TestCase("en_GB", "eng")]
        [TestCase("English", "eng")]
        [TestCase(" english ", "eng")]
        [TestCase("dut", "nld")]
        [TestCase("fre", "fra")]
        [TestCase("Dutch", "nld")]
        [TestCase("Catalan", "cat")]
        public void should_map_codes_and_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("Dutch; Flemish", "nld")]
        [TestCase("Catalan; Valencian", "cat")]
        [TestCase("Spanish; Castilian", "spa")]
        [TestCase("Panjabi; Punjabi", "pan")]
        [TestCase("Romanian; Moldavian; Moldovan", "ron")]
        [TestCase("Kirghiz; Kyrgyz", "kir")]
        [TestCase("Gaelic; Scottish Gaelic", "gla")]
        [TestCase("Bokmål, Norwegian; Norwegian Bokmål", "nob")]
        [TestCase("Norwegian Nynorsk; Nynorsk, Norwegian", "nno")]
        public void should_map_names_that_list_alternatives(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("Greek, Modern (1453-)", "ell")]
        [TestCase("Swahili", "swa")]
        [TestCase("Malay", "msa")]
        [TestCase("Central Khmer", "khm")]
        public void should_map_other_iso_639_2_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("null")]
        [TestCase("NULL")]
        [TestCase("not a language")]
        [TestCase("; ;")]
        [TestCase(", ,")]
        [TestCase("-en")]
        [TestCase("-")]
        [TestCase(".")]
        [TestCase("()")]
        [TestCase("(english)")]
        [TestCase("日本語")]
        [TestCase("Français")]
        [TestCase("Algonquian languages")]
        [TestCase("old english")]
        [TestCase("creoles and pidgins, english based")]
        public void should_return_null_when_unknown_or_empty(string raw)
        {
            raw.CanonicalizeLanguage().Should().BeNull();
        }

        [Test]
        public void should_return_null_for_very_long_values()
        {
            ("english " + new string('x', 10000)).CanonicalizeLanguage().Should().BeNull();
            string.Join(", ", Enumerable.Repeat("english", 2000)).CanonicalizeLanguage().Should().BeNull();
        }

        [Test]
        public void should_map_long_lists_within_the_limit()
        {
            (string.Join(", ", Enumerable.Repeat("xx", 40)) + ", english").CanonicalizeLanguage().Should().Be("eng");
        }

        [TestCase("en-", "eng")]
        [TestCase("EN", "eng")]
        [TestCase("  English  ", "eng")]
        [TestCase("english  (united   states)", "eng")]
        public void should_tolerate_case_whitespace_and_separators(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("iw", "heb")]
        [TestCase("in", "ind")]
        [TestCase("ji", "yid")]
        [TestCase("mo", "ron")]
        [TestCase("jw", "jav")]
        [TestCase("sh", "hbs")]
        [TestCase("iw-IL", "heb")]
        [TestCase("in_ID", "ind")]
        public void should_map_retired_two_letter_codes(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("English (US)")]
        [TestCase("English (UK)")]
        [TestCase("English (United States)")]
        [TestCase("English (United Kingdom)")]
        [TestCase("English (Australia)")]
        [TestCase("English (Canada)")]
        [TestCase("American English")]
        [TestCase("British English")]
        [TestCase("eng.")]
        [TestCase("Eng.")]
        public void should_map_english_variants(string raw)
        {
            raw.CanonicalizeLanguage().Should().Be("eng");
        }

        [TestCase("Farsi", "fas")]
        [TestCase("Mandarin", "zho")]
        [TestCase("Cantonese", "zho")]
        [TestCase("Gaelic", "gla")]
        [TestCase("Irish Gaelic", "gle")]
        [TestCase("Scottish Gaelic", "gla")]
        [TestCase("Flemish", "nld")]
        [TestCase("Castilian", "spa")]
        [TestCase("Valencian", "cat")]
        [TestCase("Brazilian Portuguese", "por")]
        [TestCase("Portuguese (Brazil)", "por")]
        public void should_map_informal_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }

        [TestCase("English, Spanish", "eng")]
        [TestCase("English, Spanish; French", "eng")]
        [TestCase("Spanish, English", "spa")]
        [TestCase("English and French", "eng")]
        [TestCase("Xyzzy, French", "fra")]
        [TestCase("English (US), Spanish", "eng")]
        [TestCase("Farsi, English", "fas")]
        [TestCase("Bokmål, Norwegian", "nob")]
        [TestCase("Nynorsk, Norwegian", "nno")]
        [TestCase("Greek, Modern (1453-)", "ell")]
        [TestCase("Gaelic, Scottish", "gla")]
        public void should_map_comma_lists_after_whole_names(string raw, string expected)
        {
            raw.CanonicalizeLanguage().Should().Be(expected);
        }
    }
}
