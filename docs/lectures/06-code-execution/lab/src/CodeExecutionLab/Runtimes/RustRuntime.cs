using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace CodeExecutionLab.Runtimes;

/// <summary>
/// Runtime kompilujący i uruchamiający kod w języku Rust za pomocą kompilatora <c>rustc</c>.
/// Każdy program jest kompilowany i uruchamiany w osobnym katalogu tymczasowym bez przekazywania sekretów.
/// </summary>
public sealed class RustRuntime : ICodeRuntime
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private static readonly string[] CompileAllowedEnvVars =
    [
        "PATH",
        "SystemRoot",
        "WINDIR",
        "SystemDrive",
        "TEMP",
        "TMP",
        "USERPROFILE",
        "ProgramFiles",
        "ProgramFiles(x86)",
        "ProgramData",
        "ALLUSERSPROFILE",
        "LOCALAPPDATA",
        "APPDATA",
        "ComSpec",
        "RUSTUP_HOME",
        "CARGO_HOME"
    ];

    public async Task<ExecutionResult> ExecuteAsync(ExecutionRequest request, CancellationToken cancellationToken)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(request.Code);
        Console.ResetColor();
        if (request.Language != CodeLanguage.Rust)
        {
            return ExecutionResult.Rejected(
                $"RustRuntime obsługuje wyłącznie język Rust (otrzymano: '{request.Language}').");
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return ExecutionResult.Cancelled();
        }

        var tempDir = Path.Combine(Path.GetTempPath(), $"code-exec-rust-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var sourcePath = Path.Combine(tempDir, "main.rs");
            var outputPath = Path.Combine(tempDir, OperatingSystem.IsWindows() ? "main.exe" : "main");

            await File.WriteAllTextAsync(sourcePath, request.Code, Utf8NoBom, cancellationToken);

            // Etap 1: kompilacja (rustc) z minimalną białą listą zmiennych systemowych.
            var compilePsi = new ProcessStartInfo
            {
                FileName = ResolveRustcPath(),
                WorkingDirectory = tempDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            compilePsi.ArgumentList.Add(sourcePath);
            compilePsi.ArgumentList.Add("-o");
            compilePsi.ArgumentList.Add(outputPath);
            compilePsi.ArgumentList.Add("--color");
            compilePsi.ArgumentList.Add("never");
            ApplyMinimalCompileEnvironment(compilePsi);

            var compileResult = await RunProcessAsync(compilePsi, cancellationToken);
            if (!compileResult.Success)
            {
                return compileResult;
            }

            // Etap 2: uruchomienie skompilowanego programu w czystym środowisku bez sekretów.
            var runPsi = new ProcessStartInfo
            {
                FileName = outputPath,
                WorkingDirectory = tempDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            ApplyMinimalRunEnvironment(runPsi);

            return await RunProcessAsync(runPsi, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return ExecutionResult.Cancelled();
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    private static async Task<ExecutionResult> RunProcessAsync(
        ProcessStartInfo startInfo,
        CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = startInfo };

        try
        {
            if (!process.Start())
            {
                return new ExecutionResult(
                    ExecutionStatus.Failed,
                    null,
                    string.Empty,
                    $"Nie udało się uruchomić procesu '{startInfo.FileName}'.");
            }
        }
        catch (Win32Exception ex)
        {
            return new ExecutionResult(
                ExecutionStatus.Failed,
                null,
                string.Empty,
                $"Nie można uruchomić '{startInfo.FileName}': {ex.Message}");
        }

        // Odczyt stdout i stderr równolegle zapobiega zakleszczeniu przy pełnym buforze potoku.
        var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            await WaitBrieflyAfterKillAsync(process);
            return ExecutionResult.Cancelled();
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        var status = process.ExitCode == 0 ? ExecutionStatus.Succeeded : ExecutionStatus.Failed;

        return new ExecutionResult(status, process.ExitCode, stdout, stderr);
    }

    private static string ResolveRustcPath()
    {
        var cargoRustc = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".cargo",
            "bin",
            OperatingSystem.IsWindows() ? "rustc.exe" : "rustc");

        return File.Exists(cargoRustc) ? cargoRustc : "rustc";
    }

    private static void ApplyMinimalCompileEnvironment(ProcessStartInfo psi)
    {
        psi.Environment.Clear();
        foreach (var name in CompileAllowedEnvVars)
        {
            if (Environment.GetEnvironmentVariable(name) is { } value)
            {
                psi.Environment[name] = value;
            }
        }
    }

    private static void ApplyMinimalRunEnvironment(ProcessStartInfo psi)
    {
        psi.Environment.Clear();
        if (OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("SystemRoot") is { } sysRoot)
        {
            psi.Environment["SystemRoot"] = sysRoot;
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // Proces mógł zakończyć się tuż przed wywołaniem Kill.
        }
    }

    private static async Task WaitBrieflyAfterKillAsync(Process process)
    {
        try
        {
            using var waitCts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await process.WaitForExitAsync(waitCts.Token);
        }
        catch
        {
            // Ignorujemy — proces został już ubity lub przekroczył krótki czas oczekiwania.
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Na Windows system może krótko trzymać uchwyt do zabitego .exe — nie przerywamy wyniku.
        }
    }
}
