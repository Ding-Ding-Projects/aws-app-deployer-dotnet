using System.Diagnostics;
using System.IO;

namespace AwsAppDeployer.Services;

public sealed class DockerCli
{
    public async Task RunAsync(
        IReadOnlyList<string> arguments,
        string? standardInputLine,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = standardInputLine is not null,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        try
        {
            if (!process.Start())
                throw new InvalidOperationException("Docker did not start.");
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            throw new InvalidOperationException("Docker CLI was not found. Install Docker Desktop, wait until its engine is ready, and retry.", exception);
        }

        Task stdout = Task.CompletedTask;
        Task stderr = Task.CompletedTask;
        try
        {
            if (standardInputLine is not null)
            {
                await process.StandardInput.WriteLineAsync(standardInputLine.AsMemory(), cancellationToken);
                await process.StandardInput.FlushAsync(cancellationToken);
                process.StandardInput.Close();
            }

            stdout = PumpAsync(process.StandardOutput, output, cancellationToken);
            stderr = PumpAsync(process.StandardError, output, cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            await Task.WhenAll(stdout, stderr);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None);
            try { await Task.WhenAll(stdout, stderr); }
            catch (OperationCanceledException) { }
            throw;
        }

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Docker exited with code {process.ExitCode}. Review the output above and confirm the Docker engine and registry source are available.");
    }

    private static async Task PumpAsync(StreamReader reader, Action<string> output, CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
            if (!string.IsNullOrWhiteSpace(line))
                output(line);
    }
}
