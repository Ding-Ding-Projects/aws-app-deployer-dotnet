// Bounded local Git and disk reporting for Status Hub sessions.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StatusHub
{
    public static class StatusHubWorktreeReporter
    {
        private const int GitTimeoutMs = 10000;
        private const int MaxGitOutputBytes = 4 * 1024 * 1024;
        private const int MaxWorktreeRoots = StatusHubProtocol.MaxWorktrees;
        private const int MaxQueuedDirectories = 8192;
        private static readonly HashSet<string> SkippedDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".git", "node_modules", "dist", "dist-release", "out"
        };

        public static string MachineLabel()
        {
            try
            {
                string value = Environment.MachineName;
                return string.IsNullOrEmpty(value) ? "unknown-machine" : value;
            }
            catch { return "unknown-machine"; }
        }

        public static async Task<StatusHubResult<IList<StatusHubWorktree>>> CollectAsync(
            string repositoryPath = null,
            IEnumerable<string> extraRoots = null,
            TimeSpan? walkBudget = null,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            List<StatusHubWarning> warnings = new List<StatusHubWarning>();
            string root = SafeFullPath(repositoryPath ?? Environment.CurrentDirectory);
            if (string.IsNullOrEmpty(root)) return StatusHubResult<IList<StatusHubWorktree>>.Failure("INVALID_REPOSITORY_PATH", "A repository path could not be resolved.");
            HashSet<string> roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool inventoryIncomplete = false;
            CommandResult listed = await RunGitAsync(new[] { "worktree", "list", "--porcelain" }, root, cancellationToken).ConfigureAwait(false);
            if (listed.Ok)
            {
                string[] lines = listed.Output.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                for (int index = 0; index < lines.Length; index++)
                {
                    if (!lines[index].StartsWith("worktree ", StringComparison.Ordinal)) continue;
                    string candidate = SafeFullPath(lines[index].Substring(9).Trim());
                    if (string.IsNullOrEmpty(candidate) || roots.Count >= MaxWorktreeRoots) { inventoryIncomplete = true; continue; }
                    roots.Add(candidate);
                }
            }
            else
            {
                roots.Add(root);
                warnings.Add(new StatusHubWarning("worktrees", "git worktree list was unavailable; only the current path was inspected."));
            }
            if (extraRoots != null)
            {
                foreach (string extra in extraRoots)
                {
                    string resolved = SafeFullPath(extra);
                    if (string.IsNullOrEmpty(resolved) || roots.Count >= MaxWorktreeRoots) inventoryIncomplete = true;
                    else roots.Add(resolved);
                }
            }
            List<StatusHubWorktree> result = new List<StatusHubWorktree>();
            DateTime deadline = DateTime.UtcNow.Add(walkBudget.GetValueOrDefault(TimeSpan.FromSeconds(2)));
            foreach (string candidate in roots)
            {
                if (cancellationToken.IsCancellationRequested) return StatusHubResult<IList<StatusHubWorktree>>.Failure("CANCELLED", "Worktree reporting was cancelled.", warnings: warnings);
                StatusHubWorktree item = await InspectAsync(candidate, deadline, inventoryIncomplete, cancellationToken).ConfigureAwait(false);
                if (item != null) result.Add(item);
            }
            return StatusHubResult<IList<StatusHubWorktree>>.Success(result, warnings);
        }

        private static async Task<StatusHubWorktree> InspectAsync(string path, DateTime deadline, bool inventoryIncomplete, CancellationToken cancellationToken)
        {
            CommandResult commit = await RunGitAsync(new[] { "rev-parse", "HEAD" }, path, cancellationToken).ConfigureAwait(false);
            string commitText = commit.Ok ? commit.Output.Trim().ToLowerInvariant() : string.Empty;
            if (!IsCommit(commitText)) return new StatusHubWorktree { Path = path, Incomplete = true };
            CommandResult branch = await RunGitAsync(new[] { "rev-parse", "--abbrev-ref", "HEAD" }, path, cancellationToken).ConfigureAwait(false);
            CommandResult status = await RunGitAsync(new[] { "status", "--porcelain" }, path, cancellationToken).ConfigureAwait(false);
            bool sizeIncomplete;
            long bytes = MeasureBytes(path, deadline, out sizeIncomplete);
            return new StatusHubWorktree
            {
                Path = path,
                Branch = branch.Ok ? StatusHubBuilders.Clean(branch.Output, StatusHubProtocol.WorktreeBranchMax) : string.Empty,
                Commit = commitText,
                Bytes = bytes,
                Dirty = !status.Ok || !string.IsNullOrWhiteSpace(status.Output),
                Incomplete = inventoryIncomplete || !branch.Ok || !status.Ok || sizeIncomplete
            };
        }

        private static long MeasureBytes(string root, DateTime deadline, out bool incomplete)
        {
            incomplete = false;
            long total = 0;
            Queue<string> queue = new Queue<string>();
            queue.Enqueue(root);
            while (queue.Count > 0 && DateTime.UtcNow <= deadline)
            {
                string directory = queue.Dequeue();
                string[] files;
                try { files = Directory.GetFiles(directory); } catch { incomplete = true; continue; }
                for (int index = 0; index < files.Length && DateTime.UtcNow <= deadline; index++)
                {
                    try
                    {
                        FileInfo info = new FileInfo(files[index]);
                        if (info.Exists) total = SafeAdd(total, info.Length);
                    }
                    catch { }
                }
                string[] directories;
                try { directories = Directory.GetDirectories(directory); } catch { incomplete = true; continue; }
                for (int index = 0; index < directories.Length && DateTime.UtcNow <= deadline; index++)
                {
                    string name;
                    DirectoryInfo child;
                    try
                    {
                        child = new DirectoryInfo(directories[index]);
                        if ((child.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        name = child.Name;
                    }
                    catch { continue; }
                    if (!SkippedDirectories.Contains(name))
                    {
                        if (queue.Count >= MaxQueuedDirectories) incomplete = true;
                        else queue.Enqueue(directories[index]);
                    }
                }
            }
            if (queue.Count > 0 || DateTime.UtcNow > deadline) incomplete = true;
            return total;
        }

        private static long SafeAdd(long left, long right)
        {
            if (right < 0 || long.MaxValue - left < right) return long.MaxValue;
            return left + right;
        }

        private static async Task<CommandResult> RunGitAsync(string[] arguments, string workingDirectory, CancellationToken cancellationToken)
        {
            return await RunProcessAsync("git", arguments, workingDirectory, cancellationToken).ConfigureAwait(false);
        }

        private static async Task<CommandResult> RunProcessAsync(string executable, string[] arguments, string workingDirectory, CancellationToken cancellationToken)
        {
            StatusHubChildResult child = await StatusHubProcess.RunAsync(executable, JoinArguments(arguments), workingDirectory, string.Empty, GitTimeoutMs, MaxGitOutputBytes, 16 * 1024, cancellationToken).ConfigureAwait(false);
            return new CommandResult
            {
                Ok = child.Started && !child.TimedOut && !child.OutputTooLarge && !child.OutputReadFailed && child.ExitCode == 0,
                Output = child.StandardOutput ?? string.Empty
            };
        }

        private static string JoinArguments(IEnumerable<string> arguments)
        {
            StringBuilder result = new StringBuilder();
            bool first = true;
            foreach (string argument in arguments)
            {
                if (!first) result.Append(' ');
                first = false;
                result.Append(QuoteWindowsArgument(argument));
            }
            return result.ToString();
        }

        private static string QuoteWindowsArgument(string value)
        {
            string input = value ?? string.Empty;
            StringBuilder output = new StringBuilder(input.Length + 2);
            output.Append('"');
            int slashes = 0;
            for (int index = 0; index < input.Length; index++)
            {
                char current = input[index];
                if (current == '\\') { slashes++; continue; }
                if (current == '"')
                {
                    output.Append('\\', slashes * 2 + 1).Append('"');
                    slashes = 0;
                    continue;
                }
                output.Append('\\', slashes).Append(current);
                slashes = 0;
            }
            output.Append('\\', slashes * 2).Append('"');
            return output.ToString();
        }

        private static string SafeFullPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            try { return Path.GetFullPath(path); } catch { return string.Empty; }
        }

        private static bool IsCommit(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length < 7 || value.Length > StatusHubProtocol.WorktreeCommitMax) return false;
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (!((current >= '0' && current <= '9') || (current >= 'a' && current <= 'f'))) return false;
            }
            return true;
        }

        private sealed class CommandResult
        {
            public bool Ok;
            public string Output = string.Empty;
        }
    }
}
