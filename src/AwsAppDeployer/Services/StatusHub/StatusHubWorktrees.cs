// Machine and git worktree reporting for the .NET Status Hub client.
//
// Same behavior as js/worktree-inventory.mjs: git is invoked directly, malformed
// entries are dropped rather than guessed, and the disk walk is bounded by a
// wall-clock budget so reporting can never stall the caller.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace StatusHub
{
    public static class StatusHubWorktrees
    {
        private const int GitTimeoutMs = 10000;
        private const int DefaultWalkBudgetMs = 2000;
        private static readonly string[] SkippedDirectories = { "node_modules", ".git", "dist", "dist-release", "out" };

        private static string? Git(string workingDirectory, params string[] arguments)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "git";
                for (int index = 0; index < arguments.Length; index++)
                {
#if NET8_0_OR_GREATER
                    info.ArgumentList.Add(arguments[index]);
#else
                    info.Arguments = info.Arguments + (info.Arguments.Length > 0 ? " " : "") + arguments[index];
#endif
                }
                info.WorkingDirectory = workingDirectory;
                info.UseShellExecute = false;
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
                info.CreateNoWindow = true;
                using (Process? process = Process.Start(info))
                {
                    if (process == null) return null;
                    string stdout = process.StandardOutput.ReadToEnd();
                    process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(GitTimeoutMs)) { try { process.Kill(); } catch (Exception) { } return null; }
                    return process.ExitCode == 0 ? stdout : null;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Bounded recursive byte count; returns what it measured inside the budget.</summary>
        public static long MeasureBytes(string root, int budgetMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(budgetMs > 0 ? budgetMs : DefaultWalkBudgetMs);
            long total = 0;
            Queue<string> queue = new Queue<string>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                if (DateTime.UtcNow > deadline) break;
                string dir = queue.Dequeue();
                string[] files;
                string[] directories;
                try
                {
                    files = Directory.GetFiles(dir);
                    directories = Directory.GetDirectories(dir);
                }
                catch (Exception)
                {
                    continue;
                }
                for (int index = 0; index < files.Length; index++)
                {
                    if (DateTime.UtcNow > deadline) break;
                    try { total += new FileInfo(files[index]).Length; }
                    catch (Exception) { }
                }
                for (int index = 0; index < directories.Length; index++)
                {
                    string name = Path.GetFileName(directories[index]);
                    bool skipped = false;
                    for (int skip = 0; skip < SkippedDirectories.Length; skip++) if (SkippedDirectories[skip] == name) { skipped = true; break; }
                    if (!skipped) queue.Enqueue(directories[index]);
                }
            }
            return total;
        }

        private static StatusHubWorktree? Inspect(string path, int walkBudgetMs)
        {
            string? commitOut = Git(path, "rev-parse", "HEAD");
            string commit = (commitOut ?? "").Trim().ToLowerInvariant();
            if (!IsHexCommit(commit)) return null;
            string? branchOut = Git(path, "rev-parse", "--abbrev-ref", "HEAD");
            string? statusOut = Git(path, "status", "--porcelain");
            StatusHubWorktree entry = new StatusHubWorktree();
            entry.Path = Path.GetFullPath(path);
            entry.Branch = (branchOut ?? "").Trim();
            entry.Commit = commit;
            entry.Bytes = MeasureBytes(path, walkBudgetMs);
            entry.Dirty = statusOut == null || statusOut.Trim().Length > 0;
            return entry;
        }

        /// <summary>Collects every worktree linked to the repository at repoPath, plus any
        /// extra roots. Unreadable entries are dropped, matching the hub schema exactly.</summary>
        public static List<StatusHubWorktree> Collect(string repoPath, IEnumerable<string>? extraRoots = null, int walkBudgetMs = DefaultWalkBudgetMs)
        {
            List<string> roots = new List<string>();
            string? listed = Git(repoPath, "worktree", "list", "--porcelain");
            if (listed != null)
            {
                string[] lines = listed.Split('\n');
                for (int index = 0; index < lines.Length; index++)
                {
                    if (lines[index].StartsWith("worktree ", StringComparison.Ordinal))
                    {
                        string root = lines[index].Substring("worktree ".Length).Trim();
                        if (!roots.Contains(root)) roots.Add(root);
                    }
                }
            }
            else
            {
                roots.Add(repoPath);
            }
            if (extraRoots != null)
            {
                foreach (string extra in extraRoots) if (!roots.Contains(extra)) roots.Add(extra);
            }
            List<StatusHubWorktree> worktrees = new List<StatusHubWorktree>();
            for (int index = 0; index < roots.Count; index++)
            {
                StatusHubWorktree? entry = Inspect(roots[index], walkBudgetMs);
                if (entry != null) worktrees.Add(entry);
            }
            return worktrees;
        }

        /// <summary>The machine label the aggregated capacity dashboard groups by.</summary>
        public static string MachineLabel()
        {
            try { return Environment.MachineName; }
            catch (Exception) { return "unknown-machine"; }
        }

        private static bool IsHexCommit(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length < 7 || value.Length > 64) return false;
            for (int index = 0; index < value.Length; index++)
            {
                if (!Uri.IsHexDigit(value[index])) return false;
            }
            return true;
        }
    }
}
