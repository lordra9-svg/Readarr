using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.Commands
{
    [TestFixture]
    public class RescanFoldersCommandFixture : TestBase
    {
        [Test]
        public void scheduled_scan_should_reconsider_unmatched_files()
        {
            new RescanFoldersCommand().Filter.Should().Be(FilterFilesType.Matched);
        }
    }
}
