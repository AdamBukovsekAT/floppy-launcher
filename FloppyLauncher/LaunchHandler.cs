using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FloppyLauncher
{
    internal class LaunchHandler
    {
        public LaunchResult Launch(string launchString)
        {
            if (string.IsNullOrWhiteSpace(launchString))
                return LaunchResult.Fail("launch.txt is empty");

            string s = launchString.Trim();

            if (s.StartsWith("steam_", StringComparison.OrdinalIgnoreCase))
            {
                string appId = s.Substring("steam_".Length).Trim();
                if (string.IsNullOrEmpty(appId))
                {
                    return LaunchResult.Fail("steam_ prefix found but App ID missing");
                }
                return LaunchUri($"steam://rungameid/{appId}", $"Steam game {appId}");
            }

            if (s.StartsWith("epic_", StringComparison.OrdinalIgnoreCase))
            {
                string appName = s.Substring("epic_".Length).Trim();
                if (string.IsNullOrEmpty(appName))
                    return LaunchResult.Fail("epic_ prefix found but App Name missing");

                string uri = $"com.epicgames.launcher://apps/{appName}?action=launch&silent=true";
                return LaunchUri(uri, $"Epic Game: {appName}");
            }

            return LaunchGeneric(s);
        }

        private static LaunchResult LaunchUri(string uri, string description)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = uri,
                    UseShellExecute = true
                });
                return LaunchResult.Ok($"Launching {description}.");
            }
            catch (Exception ex)
            {
                return LaunchResult.Fail($"Could not launch {description}: {ex.Message}");
            }
        }

        private static LaunchResult LaunchGeneric(string target)
        {
            try
            {
                string resolved = target;

                if (!Uri.IsWellFormedUriString(target, UriKind.Absolute) &&
                    !File.Exists(target) &&
                    !Directory.Exists(target))
                {
                    return LaunchResult.Fail(
                        $"File or path not found: \"{target}\"\n\n" +
                        "Make sure the path is absolute and is a valid URI");
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = resolved,
                    UseShellExecute = true
                });

                return LaunchResult.Ok($"Opening {Path.GetFileName(target)}.");
            }
            catch (Exception ex)
            {
                return LaunchResult.Fail($"Could not open \"{target}\": {ex.Message}");
            }
        }

        public class LaunchResult
        {
            public bool Success { get; }
            public string Message {  get; }

            private LaunchResult(bool success, string message)
            {
                Success = success;
                Message = message;
            }

            public static LaunchResult Ok(string message) => new LaunchResult(true, message);
            public static LaunchResult Fail(string message) => new LaunchResult (false, message);
        }
    }
}
