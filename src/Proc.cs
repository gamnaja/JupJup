using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace JupJup {
    /// <summary>Runs media tools as hidden child processes that die with us or on cancel.</summary>
    internal static class Proc {
        // CommandLineToArgvW rules for URLs and Windows paths including trailing backslashes.
        public static string Quote(string value) {
            // Plain switches stay bare: cmd.exe and some tools do not accept a quoted "/c".
            if (value.Length > 0 && value.IndexOfAny(new[] { ' ', '\t', '"', '&', '|', '<', '>', '^' }) < 0) return value;
            var result = new StringBuilder("\"");
            int slashes = 0;
            foreach (char ch in value) {
                if (ch == '\\') { slashes++; continue; }
                result.Append('\\', ch == '"' ? slashes * 2 + 1 : slashes);
                result.Append(ch);
                slashes = 0;
            }
            return result.Append('\\', slashes * 2).Append('"').ToString();
        }

        public static int Run(string exe, IList<string> args, string workDir, IDictionary<string, string> env,
                              Action<string> onLine, CancellationToken ct) {
            return Run(exe, args, workDir, env, onLine, null, ct);
        }

        /// <summary>onError receives stderr lines; when null they go to onLine too.</summary>
        public static int Run(string exe, IList<string> args, string workDir, IDictionary<string, string> env,
                              Action<string> onLine, Action<string> onError, CancellationToken ct) {
            if (onError == null) onError = onLine;
            ct.ThrowIfCancellationRequested();
            var info = new ProcessStartInfo(exe, string.Join(" ", args.Select(Quote))) {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
                StandardOutputEncoding = new UTF8Encoding(false), StandardErrorEncoding = new UTF8Encoding(false)
            };
            if (!string.IsNullOrEmpty(workDir)) info.WorkingDirectory = workDir;
            info.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            if (env != null) foreach (var kv in env) info.EnvironmentVariables[kv.Key] = kv.Value;
            using (var process = Process.Start(info))
            using (var job = new ChildJob(process))
            using (ct.Register(delegate { Stop(process, job); })) {
                process.StandardInput.Close();
                var stdout = Task.Run(delegate {
                    string line;
                    while ((line = process.StandardOutput.ReadLine()) != null) onLine(line);
                });
                string err;
                while ((err = process.StandardError.ReadLine()) != null) onError(err);
                stdout.GetAwaiter().GetResult();
                process.WaitForExit();
                ct.ThrowIfCancellationRequested();
                return process.ExitCode;
            }
        }

        private static void Stop(Process process, ChildJob job) {
            try {
                if (process.HasExited) return;
                if (job.Terminate()) return;
                var kill = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "taskkill.exe"),
                    "/PID " + process.Id + " /T /F") { UseShellExecute = false, CreateNoWindow = true };
                using (var tree = Process.Start(kill)) {
                    if (!tree.WaitForExit(3000) && !tree.HasExited) tree.Kill();
                }
                if (!process.HasExited) process.Kill();
            } catch (InvalidOperationException) { /* finished before cancellation */ }
        }

        // A Windows job groups the tool and its own children (ffmpeg, deno). Closing it kills them all.
        private sealed class ChildJob : IDisposable {
            [StructLayout(LayoutKind.Sequential)]
            private struct Limits {
                public long PerProcess, PerJob; public uint Flags;
                public UIntPtr MinWorkingSet, MaxWorkingSet; public uint ActiveProcessLimit;
                public UIntPtr Affinity; public uint PriorityClass, SchedulingClass;
            }
            [StructLayout(LayoutKind.Sequential)]
            private struct Extended {
                public Limits Basic;
                public ulong ReadOps, WriteOps, OtherOps, ReadBytes, WriteBytes, OtherBytes;
                public UIntPtr ProcessMemory, JobMemory, PeakProcess, PeakJob;
            }
            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateJobObject(IntPtr attributes, string name);
            [DllImport("kernel32.dll")] private static extern bool SetInformationJobObject(IntPtr job, int info, ref Extended limits, uint size);
            [DllImport("kernel32.dll")] private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
            [DllImport("kernel32.dll")] private static extern bool TerminateJobObject(IntPtr job, uint exitCode);
            [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
            private IntPtr handle;
            public ChildJob(Process process) {
                handle = CreateJobObject(IntPtr.Zero, null);
                if (handle == IntPtr.Zero) return;
                var limits = new Extended();
                limits.Basic.Flags = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                if (!SetInformationJobObject(handle, 9, ref limits, (uint)Marshal.SizeOf(typeof(Extended))) ||
                    !AssignProcessToJobObject(handle, process.Handle)) Dispose();
            }
            public bool Terminate() { return handle != IntPtr.Zero && TerminateJobObject(handle, 1); }
            public void Dispose() { if (handle != IntPtr.Zero) { CloseHandle(handle); handle = IntPtr.Zero; } }
        }
    }
}
