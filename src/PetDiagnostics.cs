using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ElizabethDesktopPet
{
    internal static class PetDiagnostics
    {
        internal static string SaveFailure(Exception error)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "Elizabeth-LastError.txt");
                using (var process = Process.GetCurrentProcess())
                using (var report = new StreamWriter(path, false, Encoding.UTF8))
                {
                    report.WriteLine(DateTimeOffset.Now.ToString("o"));
                    report.WriteLine("Process {0}", process.Id);
                    report.WriteLine("Working set {0:F1} MiB", process.WorkingSet64 / 1048576.0);
                    report.WriteLine("Private memory {0:F1} MiB", process.PrivateMemorySize64 / 1048576.0);
                    var native = error as Win32Exception;
                    if (native != null)
                        report.WriteLine("Win32 error {0}", native.NativeErrorCode);
                    report.WriteLine();
                    report.WriteLine(error);
                }
                return path;
            }
            catch
            {
                // Report creation can also fail when the OS is short on resources.
                return null;
            }
        }
    }
}
