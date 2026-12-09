using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MediaInfoFormatterFixture : CoreTest
    {
        [Test]
        public void should_return_empty_bitrate_when_bitrate_is_zero()
        {
            MediaInfoFormatter.FormatAudioBitrate(new MediaInfoModel { AudioBitrate = 0 }).Should().BeEmpty();
        }

        [Test]
        public void should_format_known_bitrate()
        {
            MediaInfoFormatter.FormatAudioBitrate(new MediaInfoModel { AudioBitrate = 128 }).Should().Be("128 kbps");
        }

        [Test]
        public void should_return_empty_sample_rate_when_sample_rate_is_zero()
        {
            MediaInfoFormatter.FormatAudioSampleRate(new MediaInfoModel { AudioSampleRate = 0 }).Should().BeEmpty();
        }

        [Test]
        public void should_format_known_sample_rate()
        {
            MediaInfoFormatter.FormatAudioSampleRate(new MediaInfoModel { AudioSampleRate = 48000 }).Should().Be("48kHz");
        }
    }
}
