using System.Diagnostics;
using System.Net.Sockets;

namespace SmartLiving.Runner;

internal static class Program
{
    private static readonly List<Process> RunningProcesses = [];

    private static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================================");
        Console.WriteLine("           🚀 SmartLiving Full-Stack Backend Launcher             ");
        Console.WriteLine("==================================================================");
        Console.ResetColor();

        var baseDir = AppContext.BaseDirectory;
        var serverDir = FindServerDirectory(Directory.GetCurrentDirectory())
            ?? FindServerDirectory(baseDir);

        if (serverDir is null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Could not locate 'src/SmartLiving.Api' directory.");
            Console.ResetColor();
            return 1;
        }

        var apiPath = Path.Combine(serverDir, "src", "SmartLiving.Api", "SmartLiving.Api.csproj");
        var gatewayPath = Path.Combine(serverDir, "src", "SmartLiving.Gateway", "SmartLiving.Gateway.csproj");

        var runApi = args.Length == 0 || args.Contains("api", StringComparer.OrdinalIgnoreCase) || args.Contains("all", StringComparer.OrdinalIgnoreCase);
        var runGateway = args.Length == 0 || args.Contains("gateway", StringComparer.OrdinalIgnoreCase) || args.Contains("all", StringComparer.OrdinalIgnoreCase);

        // Core API port 5080 (avoids collision with Java/Tomcat on 8080)
        const int apiPort = 5080;
        const int gatewayPort = 8088;

        Console.WriteLine($"  • Core API (:5080):     {(runApi ? "http://localhost:" + apiPort : "SKIPPED")}");
        Console.WriteLine($"  • API Gateway (:8088):  {(runGateway ? "http://localhost:" + gatewayPort : "SKIPPED")}");
        Console.WriteLine($"  • Swagger Gateway UI:   http://localhost:{gatewayPort}/swagger");
        Console.WriteLine($"  • Database Target:      Local SQL Server Express (MSSQL$SQLEXPRESS)");
        Console.WriteLine("==================================================================");
        Console.WriteLine("Press Ctrl+C to terminate all backend services.\n");

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            StopAll();
            Environment.Exit(0);
        };

        AppDomain.CurrentDomain.ProcessExit += (_, _) => StopAll();

        try
        {
            if (runApi)
            {
                StartService("API", apiPath, serverDir, ConsoleColor.Green, $"--urls http://localhost:{apiPort}");
                // Give API a moment to spin up and apply database migrations before Gateway starts
                Thread.Sleep(2000);
            }

            if (runGateway)
            {
                StartService("GATEWAY", gatewayPath, serverDir, ConsoleColor.Blue, $"--urls http://localhost:{gatewayPort} --ReverseProxy:Clusters:core:Destinations:d1:Address http://localhost:{apiPort}/");
            }

            while (RunningProcesses.Any(p => !p.HasExited))
            {
                Thread.Sleep(500);
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n[LAUNCHER ERROR] {ex.Message}");
            Console.ResetColor();
        }
        finally
        {
            StopAll();
        }

        return 0;
    }

    private static string? FindServerDirectory(string startPath)
    {
        var current = new DirectoryInfo(startPath);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "SmartLiving.sln")) &&
                Directory.Exists(Path.Combine(current.FullName, "src", "SmartLiving.Api")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }
        return null;
    }

    private static void StartService(string prefix, string projectPath, string workingDir, ConsoleColor prefixColor, string extraArgs = "")
    {
        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project \"{projectPath}\" {extraArgs}".Trim(),
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        var process = new Process { StartInfo = psi };

        process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                Console.ForegroundColor = prefixColor;
                Console.Write($"[{prefix}] ");
                Console.ResetColor();
                Console.WriteLine(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write($"[{prefix} ERR] ");
                Console.ResetColor();
                Console.WriteLine(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        RunningProcesses.Add(process);
    }

    private static void StopAll()
    {
        foreach (var p in RunningProcesses)
        {
            try
            {
                if (!p.HasExited)
                {
                    p.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // Ignore process already dead
            }
        }
        RunningProcesses.Clear();
    }
}
