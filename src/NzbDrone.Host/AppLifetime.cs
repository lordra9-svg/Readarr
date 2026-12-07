using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using NLog;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Host
{
    public class AppLifetime : IHostedService, IHandle<ApplicationShutdownRequested>
    {
        private readonly IHostApplicationLifetime _appLifetime;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IRuntimeInfo _runtimeInfo;
        private readonly IStartupContext _startupContext;
        private readonly IBrowserService _browserService;
        private readonly IProcessProvider _processProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;
        private readonly IOsInfo _osInfo;

        public static int RestartFailureExitCode { get; private set; }

        public AppLifetime(IHostApplicationLifetime appLifetime,
            IConfigFileProvider configFileProvider,
            IRuntimeInfo runtimeInfo,
            IStartupContext startupContext,
            IBrowserService browserService,
            IProcessProvider processProvider,
            IEventAggregator eventAggregator,
            Logger logger,
            IOsInfo osInfo = null)
        {
            _appLifetime = appLifetime;
            _configFileProvider = configFileProvider;
            _runtimeInfo = runtimeInfo;
            _startupContext = startupContext;
            _browserService = browserService;
            _processProvider = processProvider;
            _eventAggregator = eventAggregator;
            _logger = logger;
            _osInfo = osInfo;

            appLifetime.ApplicationStarted.Register(OnAppStarted);
            appLifetime.ApplicationStopped.Register(OnAppStopped);
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        private void OnAppStarted()
        {
            _runtimeInfo.IsStarting = false;
            _runtimeInfo.IsExiting = false;

            if (!_startupContext.Flags.Contains(StartupContext.NO_BROWSER)
                && _configFileProvider.LaunchBrowser)
            {
                _browserService.LaunchWebUI();
            }

            _eventAggregator.PublishEvent(new ApplicationStartedEvent());
        }

        private void OnAppStopped()
        {
            if (_runtimeInfo.RestartPending && !_runtimeInfo.IsWindowsService)
            {
                var entryAssembly = Assembly.GetEntryAssembly()?.Location;

                // A child spawned by a container's main process (PID 1) dies with that process, and
                // exiting only restarts the container when its restart policy says so. Replace the
                // process image in place instead.
                if (ShouldReplaceProcess(_osInfo?.IsDocker == true, Environment.ProcessId))
                {
                    var appData = _startupContext.Args.TryGetValue(StartupContext.APPDATA, out var value) ? value : null;
                    var argv = BuildReplacementArguments(_runtimeInfo.ExecutingApplication, entryAssembly, appData);

                    Console.WriteLine("Restart requested inside a container: starting Readarr again in place.");

                    // Only returns when the replacement could not be started.
                    var error = ProcessReplacement.Replace(argv);
                    RestartFailureExitCode = NormalizeRestartFailureExitCode(error);
                    Console.WriteLine("Could not start Readarr again in place (error {0}); exiting with status {1} so the container restart policy can start it.", error, RestartFailureExitCode);
                    return;
                }

                var (path, restartArgs) = BuildRestartCommand(_runtimeInfo.ExecutingApplication, entryAssembly, GetRestartArgs());

                _logger.Info("Attempting restart with arguments: {0}", restartArgs);
                _processProvider.SpawnNewProcess(path, restartArgs);
            }
        }

        public static int NormalizeRestartFailureExitCode(int error)
        {
            return error > 0 ? error : 1;
        }

        public static bool ShouldReplaceProcess(bool isDocker, int processId)
        {
            return isDocker || processId == 1;
        }

        // Under `dotnet Readarr.dll` the executing module is the dotnet host, so the entry
        // assembly has to come first or dotnet treats arguments such as /data= as the app.
        public static string[] BuildReplacementArguments(string executingApplication, string entryAssemblyPath, string appDataPath)
        {
            var argv = new List<string> { executingApplication };

            if (IsDotnetHost(executingApplication) && !entryAssemblyPath.IsNullOrWhiteSpace())
            {
                argv.Add(entryAssemblyPath);
            }

            if (!appDataPath.IsNullOrWhiteSpace())
            {
                argv.Add("/" + StartupContext.APPDATA + "=" + appDataPath);
            }

            argv.Add("/" + StartupContext.NO_BROWSER);
            argv.Add("/" + StartupContext.RESTART);

            return argv.ToArray();
        }

        public static (string Path, string Args) BuildRestartCommand(string executingApplication, string entryAssemblyPath, string args)
        {
            if (IsDotnetHost(executingApplication) && !entryAssemblyPath.IsNullOrWhiteSpace())
            {
                return (executingApplication, $"\"{entryAssemblyPath}\" {args}");
            }

            return (executingApplication, args);
        }

        private static bool IsDotnetHost(string executingApplication)
        {
            return Path.GetFileNameWithoutExtension(executingApplication ?? string.Empty)
                       .Equals("dotnet", StringComparison.OrdinalIgnoreCase);
        }

        private void Shutdown()
        {
            _logger.Info("Attempting to stop application.");
            _logger.Info("Application has finished stop routine.");
            _runtimeInfo.IsExiting = true;
            _appLifetime.StopApplication();
        }

        private string GetRestartArgs()
        {
            var args = _startupContext.PreservedArguments;

            args += " /restart";

            if (!args.Contains("/nobrowser"))
            {
                args += " /nobrowser";
            }

            return args;
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(ApplicationShutdownRequested message)
        {
            if (!_runtimeInfo.IsWindowsService)
            {
                if (message.Restarting)
                {
                    _runtimeInfo.RestartPending = true;
                }

                LogManager.Configuration = null;
                Shutdown();
            }
        }
    }
}
