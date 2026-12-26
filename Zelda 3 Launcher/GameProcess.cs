using System.Diagnostics;

namespace Zelda_3_Launcher
{
    // zelda3.log, next to the launcher: what the programs it runs have written
    internal static class GameLog
    {
        private static readonly string FilePath = Path.Combine(Program.currentDirectory, "zelda3.log");
        private const int kLimit = 51200;
        private static readonly object busy = new();

        // The output of a program arrives on more than one thread. A log that
        // can't be written (kept by another program) must not stop the work
        public static void Write(string text)
        {
            lock (busy)
            {
                try { File.AppendAllText(FilePath, text); } catch { }
            }
        }

        // Only the end of the log stays, from the start of a line
        public static void Trim()
        {
            lock (busy)
            {
                try
                {
                    if (!File.Exists(FilePath) || new FileInfo(FilePath).Length <= kLimit) return;
                    var b = File.ReadAllBytes(FilePath);
                    int start = Array.IndexOf(b, (byte)'\n', b.Length - kLimit) + 1;
                    if (start == 0) start = b.Length - kLimit;
                    File.WriteAllBytes(FilePath, b[start..]);
                }
                catch { }
            }
        }
    }

    // Runs a command in the folder of the game, for the main window and for the
    // settings. The window that waits for it keeps answering
    internal static class GameProcess
    {
        // ErrorCode and ErrorText: the error the game wrote before closing, its
        // code for the launcher ("LauncherError: <code> [detail]") and its own
        // text ("Error: ...")
        public record Result(bool Failed, string? ErrorCode, string? ErrorText);

        public static async Task<Result> Run(string command)
        {
            // before and not after: the output of the last command stays whole
            GameLog.Trim();
            GameLog.Write("\n" + DateTime.Now + "\n----------------------------\nExecuting via cmd.exe:\n /C " + command + "\n");

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/C " + command,
                    WorkingDirectory = Program.repoDir,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                },
            };
            // started by the launcher the game shows no error windows of its own:
            // it writes "LauncherError: <code>" and the launcher explains it
            process.StartInfo.EnvironmentVariables["ZELDA3_LAUNCHER"] = "1";

            string? errorCode = null, errorText = null;
            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data != null) GameLog.Write(e.Data + "\n");
            };
            process.ErrorDataReceived += (s, e) =>
            {
                if (e.Data == null) return;
                if (e.Data.StartsWith("LauncherError: "))
                    errorCode = e.Data.Substring(15).Trim();
                else if (e.Data.StartsWith("Error: "))
                    errorText = e.Data.Substring(7).Trim();
                GameLog.Write(e.Data + "\n");
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();  // the last lines of its output are read too

            // a crash has a negative code (0xC0000005 and the like)
            bool failed = process.ExitCode != 0;
            GameLog.Write(failed ? "Exit code: 0x" + process.ExitCode.ToString("X8") + "\n\n" : "\n");
            return new(failed, errorCode, errorText);
        }
    }
}
