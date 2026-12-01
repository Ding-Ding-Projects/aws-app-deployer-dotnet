// Bounded child-process execution shared by the private-emission and Git reporters.

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StatusHub
{
    internal sealed class StatusHubChildResult
    {
        public int ExitCode = -1;
        public string StandardOutput = string.Empty;
        public string StandardError = string.Empty;
        public bool Started;
        public bool TimedOut;
        public bool OutputTooLarge;
        public bool OutputReadFailed;
    }

    internal static class StatusHubProcess
    {
        private sealed class BoundedRead
        {
            public string Text = string.Empty;
            public bool TooLarge;
            public bool Failed;
        }

        public static async Task<StatusHubChildResult> RunAsync(
            string executable,
            string arguments,
            string workingDirectory,
            string input,
            int timeoutMs,
            int maxStdoutBytes,
            int maxStderrBytes,
            CancellationToken cancellationToken)
        {
            StatusHubChildResult result = new StatusHubChildResult();
            using (Process process = new Process())
            {
                try
                {
                    ProcessStartInfo info = new ProcessStartInfo
                    {
                        FileName = executable,
                        Arguments = arguments ?? string.Empty,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    if (!string.IsNullOrEmpty(workingDirectory)) info.WorkingDirectory = workingDirectory;
                    process.StartInfo = info;
                    if (!process.Start()) return result;
                    result.Started = true;
                    Task<BoundedRead> stdoutTask = ReadBoundedAsync(process.StandardOutput, maxStdoutBytes);
                    Task<BoundedRead> stderrTask = ReadBoundedAsync(process.StandardError, maxStderrBytes);
                    try
                    {
                        if (!string.IsNullOrEmpty(input)) await process.StandardInput.WriteAsync(input).ConfigureAwait(false);
                    }
                    catch { }
                    try { process.StandardInput.Close(); } catch { }

                    DateTime started = DateTime.UtcNow;
                    while (!process.HasExited)
                    {
                        bool outputOverflow = (stdoutTask.IsCompleted && ReadHasOverflow(stdoutTask)) || (stderrTask.IsCompleted && ReadHasOverflow(stderrTask));
                        if (outputOverflow)
                        {
                            result.OutputTooLarge = true;
                            TryKill(process);
                            break;
                        }
                        if (cancellationToken.IsCancellationRequested || (DateTime.UtcNow - started).TotalMilliseconds > Math.Max(1, timeoutMs))
                        {
                            result.TimedOut = true;
                            TryKill(process);
                            break;
                        }
                        await Task.Delay(20).ConfigureAwait(false);
                    }
                    try { await Task.WhenAll(stdoutTask, stderrTask).ConfigureAwait(false); } catch { }
                    BoundedRead stdout = ReadResult(stdoutTask);
                    BoundedRead stderr = ReadResult(stderrTask);
                    result.StandardOutput = Limit(stdout.Text, maxStdoutBytes);
                    result.StandardError = Limit(stderr.Text, maxStderrBytes);
                    result.OutputTooLarge = result.OutputTooLarge || stdout.TooLarge || stderr.TooLarge;
                    result.OutputReadFailed = stdout.Failed || stderr.Failed;
                    if (!result.TimedOut && !result.OutputTooLarge)
                    {
                        try { result.ExitCode = process.ExitCode; } catch { result.ExitCode = -1; }
                    }
                    return result;
                }
                catch { return result; }
            }
        }

        private static async Task<BoundedRead> ReadBoundedAsync(StreamReader reader, int maxBytes)
        {
            BoundedRead result = new BoundedRead();
            if (reader == null) return result;
            int safeMax = Math.Max(1, maxBytes);
            char[] buffer = new char[4096];
            int bytes = 0;
            StringBuilder text = new StringBuilder(Math.Min(safeMax, 8192));
            try
            {
                while (true)
                {
                    int count = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                    if (count == 0) { result.Text = text.ToString(); return result; }
                    int nextBytes = Encoding.UTF8.GetByteCount(buffer, 0, count);
                    if (nextBytes > safeMax - bytes)
                    {
                        result.TooLarge = true;
                        result.Text = text.ToString();
                        return result;
                    }
                    text.Append(buffer, 0, count);
                    bytes += nextBytes;
                }
            }
            catch
            {
                result.Failed = true;
                result.Text = text.ToString();
                return result;
            }
        }

        private static bool ReadHasOverflow(Task<BoundedRead> task)
        {
            try { return task.Status == TaskStatus.RanToCompletion && task.Result.TooLarge; } catch { return false; }
        }

        private static BoundedRead ReadResult(Task<BoundedRead> task)
        {
            try { return task.Status == TaskStatus.RanToCompletion ? task.Result : new BoundedRead { Failed = true }; }
            catch { return new BoundedRead { Failed = true }; }
        }

        private static string Limit(string value, int maxBytes)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (Encoding.UTF8.GetByteCount(value) <= Math.Max(1, maxBytes)) return value;
            return value.Substring(0, Math.Min(value.Length, 4096));
        }

        private static void TryKill(Process process)
        {
            try { if (!process.HasExited) process.Kill(); } catch { }
        }
    }
}
