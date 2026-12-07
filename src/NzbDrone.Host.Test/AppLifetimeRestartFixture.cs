using NUnit.Framework;

namespace NzbDrone.Host.Test
{
    [TestFixture]
    public class AppLifetimeRestartFixture
    {
        [Test]
        public void restart_under_the_dotnet_host_should_pass_the_entry_assembly_first()
        {
            var (path, args) = AppLifetime.BuildRestartCommand(
                "/usr/share/dotnet/dotnet",
                "/app/Readarr.dll",
                "/data=/config /nobrowser /restart");

            Assert.That(path, Is.EqualTo("/usr/share/dotnet/dotnet"));
            Assert.That(args, Is.EqualTo("\"/app/Readarr.dll\" /data=/config /nobrowser /restart"));
        }

        [TestCase("/usr/lib/dotnet/dotnet")]
        [TestCase("/usr/bin/DOTNET")]
        public void dotnet_host_detection_should_ignore_case_and_install_location(string host)
        {
            var (_, args) = AppLifetime.BuildRestartCommand(host, "/app/Readarr.dll", "/restart");

            Assert.That(args, Is.EqualTo("\"/app/Readarr.dll\" /restart"));
        }

        [TestCase("/opt/readarr/Readarr")]
        [TestCase(@"C:\ProgramData\Readarr\bin\Readarr.exe")]
        public void restart_of_a_native_app_host_should_keep_the_arguments_unchanged(string host)
        {
            var (path, args) = AppLifetime.BuildRestartCommand(host, "/opt/readarr/Readarr.dll", "/data=/config /nobrowser /restart");

            Assert.That(path, Is.EqualTo(host));
            Assert.That(args, Is.EqualTo("/data=/config /nobrowser /restart"));
        }

        [Test]
        public void restart_without_a_known_entry_assembly_should_keep_the_arguments_unchanged()
        {
            var (_, args) = AppLifetime.BuildRestartCommand("/usr/share/dotnet/dotnet", null, "/restart");

            Assert.That(args, Is.EqualTo("/restart"));
        }

        [TestCase(true, 4242, true)]
        [TestCase(false, 1, true)]
        [TestCase(true, 1, true)]
        [TestCase(false, 4242, false)]
        public void restart_should_replace_the_process_when_in_docker_or_running_as_pid_1(bool isDocker, int processId, bool expected)
        {
            Assert.That(AppLifetime.ShouldReplaceProcess(isDocker, processId), Is.EqualTo(expected));
        }

        [Test]
        public void replacement_under_the_dotnet_host_should_run_the_entry_assembly_with_the_same_data_folder()
        {
            var argv = AppLifetime.BuildReplacementArguments(
                "/usr/share/dotnet/dotnet",
                "/app/Readarr.dll",
                "/config dir");

            Assert.That(argv, Is.EqualTo(new[] { "/usr/share/dotnet/dotnet", "/app/Readarr.dll", "/data=/config dir", "/nobrowser", "/restart" }));
        }

        [Test]
        public void replacement_of_a_native_app_host_should_not_add_an_assembly()
        {
            var argv = AppLifetime.BuildReplacementArguments("/app/Readarr", "/app/Readarr.dll", null);

            Assert.That(argv, Is.EqualTo(new[] { "/app/Readarr", "/nobrowser", "/restart" }));
        }

        [TestCase(-1, 1)]
        [TestCase(0, 1)]
        [TestCase(13, 13)]
        public void a_failed_restart_should_produce_a_nonzero_exit_code(int error, int expected)
        {
            Assert.That(AppLifetime.NormalizeRestartFailureExitCode(error), Is.EqualTo(expected));
        }

        [Test]
        public void a_replacement_that_cannot_start_should_return_instead_of_throwing()
        {
            Assert.That(ProcessReplacement.Replace(new[] { "/nonexistent/readarr-test-binary" }), Is.Not.EqualTo(0));
            Assert.That(ProcessReplacement.Replace(null), Is.EqualTo(-1));
        }
    }
}
