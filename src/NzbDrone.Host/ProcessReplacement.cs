using System;
using System.Linq;
using System.Runtime.InteropServices;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Host
{
    // Replaces the running process image with a new one (POSIX exec). The PID stays the same,
    // so a container's main process can restart itself and nothing from the old process survives.
    public static class ProcessReplacement
    {
        [DllImport("libc", SetLastError = true)]
        private static extern int execv(string path, string[] argv);

        // Does not return on success. Returns -1 or the OS error number when it could not replace.
        public static int Replace(string[] argv)
        {
            if (argv == null || argv.Length == 0 || argv[0].IsNullOrWhiteSpace())
            {
                return -1;
            }

            try
            {
                // execv requires a null-terminated argument vector.
                execv(argv[0], argv.Append(null).ToArray());
                return Marshal.GetLastWin32Error();
            }
            catch (Exception)
            {
                // No libc exec on this platform.
                return -1;
            }
        }
    }
}
