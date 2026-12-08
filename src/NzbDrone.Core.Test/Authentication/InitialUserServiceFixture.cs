using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Options;
using NzbDrone.Core.Authentication;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Authentication
{
    [TestFixture]
    public class InitialUserServiceFixture : CoreTest<InitialUserService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(x => x.AuthenticationMethod)
                  .Returns(AuthenticationType.Forms);

            Mocker.GetMock<IAppFolderInfo>()
                  .SetupGet(x => x.AppDataFolder)
                  .Returns("/tmp/readarr-test");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(x => x.FileExists(It.IsAny<string>()))
                  .Returns(false);

            Mocker.GetMock<IOptions<AuthOptions>>()
                  .Setup(x => x.Value)
                  .Returns(new AuthOptions());
        }

        [Test]
        public void should_create_a_user_with_a_configured_password()
        {
            Mocker.GetMock<IUserService>()
                  .Setup(x => x.FindUser())
                  .Returns((User)null);

            Mocker.GetMock<IOptions<AuthOptions>>()
                  .Setup(x => x.Value)
                  .Returns(new AuthOptions { InitialUsername = "admin", InitialPassword = "secret" });

            Subject.Handle(new Core.Lifecycle.ApplicationStartedEvent());

            Mocker.GetMock<IUserService>()
                  .Verify(x => x.Add("admin", "secret"), Times.Once());
        }

        [Test]
        public void should_not_create_a_second_user()
        {
            Mocker.GetMock<IUserService>()
                  .Setup(x => x.FindUser())
                  .Returns(new User { Username = "readarr" });

            Subject.Handle(new Core.Lifecycle.ApplicationStartedEvent());

            Mocker.GetMock<IUserService>()
                  .Verify(x => x.Add(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_do_nothing_when_authentication_is_not_forms()
        {
            Mocker.GetMock<IConfigFileProvider>()
                  .SetupGet(x => x.AuthenticationMethod)
                  .Returns(AuthenticationType.None);

            Subject.Handle(new Core.Lifecycle.ApplicationStartedEvent());

            Mocker.GetMock<IUserService>()
                  .Verify(x => x.Add(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }
    }
}
