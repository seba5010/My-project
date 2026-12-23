using System;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace VillaDelChef.Phone
{
    public interface IDeviceNowPlayingSource
    {
        Task<string> ReadAsync(CancellationToken cancellation);
    }

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
    public sealed class WindowsNowPlayingSource : IDeviceNowPlayingSource
    {
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
        private readonly string script;
        public WindowsNowPlayingSource(string scriptPath) => script = scriptPath;

        public Task<string> ReadAsync(CancellationToken cancellation) => Task.Run(() =>
        {
            if (!Gate.Wait(0)) return null;
            try
            {
                if (cancellation.IsCancellationRequested || !File.Exists(script)) return null;
                using var process = new Process();
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = Path.Combine(System.Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                    Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8
                };
                if (cancellation.IsCancellationRequested) return null;
                process.Start();
                try
                {
                    Task<string> output = process.StandardOutput.ReadToEndAsync();
                    process.ErrorDataReceived += (_, args) => { };
                    process.BeginErrorReadLine();
                    var timer = Stopwatch.StartNew();
                    while (!process.WaitForExit(100))
                        if (cancellation.IsCancellationRequested || timer.ElapsedMilliseconds >= 4500)
                            return null;
                    return process.ExitCode == 0 && output.Wait(500) ? output.Result : null;
                }
                finally
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit(500);
                    }
                }
            }
            catch (Exception) { return null; }
            finally { Gate.Release(); }
        });
    }
#endif
}
