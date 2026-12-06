using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.BookImport.Manual;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.BookImport
{
    [TestFixture]
    public class ManualImportServiceFixture : CoreTest<ManualImportService>
    {
        [Test]
        public void should_not_throw_when_files_is_null()
        {
            Subject.Invoking(s => s.Execute(new ManualImportCommand { Files = null }))
                   .Should().NotThrow();
        }

        [Test]
        public void should_not_throw_when_files_is_empty()
        {
            Subject.Invoking(s => s.Execute(new ManualImportCommand { Files = new System.Collections.Generic.List<ManualImportFile>() }))
                   .Should().NotThrow();
        }
    }
}
