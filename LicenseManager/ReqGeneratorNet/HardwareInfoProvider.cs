using System;
using System.Diagnostics;
using System.Linq;

namespace ReqGeneratorNet
{
    public class HardwareInfoProvider
    {
        public string GetProcessorId()
        {
            try
            {
                var output = RunCommand("wmic", "cpu get processorid");
                var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                  .Select(l => l.Trim())
                                  .Where(l => !string.IsNullOrEmpty(l))
                                  .ToArray();
                if (lines.Length > 1)
                {
                    return lines[1];
                }
            }
            catch { }

            try
            {
                var output = RunCommand("powershell", "-Command \"Get-WmiObject Win32_Processor | Select-Object -ExpandProperty ProcessorId\"");
                return output.Trim();
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to retrieve Processor ID: {ex.Message}");
            }
        }

        public string GetBaseboardId()
        {
            try
            {
                var output = RunCommand("wmic", "baseboard get serialnumber");
                var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                  .Select(l => l.Trim())
                                  .Where(l => !string.IsNullOrEmpty(l))
                                  .ToArray();
                if (lines.Length > 1)
                {
                    return lines[1];
                }
            }
            catch { }

            try
            {
                var output = RunCommand("powershell", "-Command \"Get-WmiObject Win32_BaseBoard | Select-Object -ExpandProperty SerialNumber\"");
                return output.Trim();
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to retrieve Baseboard Serial Number: {ex.Message}");
            }
        }

        public object GetMachineInfo()
        {
            var procId = GetProcessorId();
            var bbId = GetBaseboardId();

            if (string.IsNullOrWhiteSpace(procId) || string.IsNullOrWhiteSpace(bbId))
            {
                throw new Exception("Hardware identifiers cannot be empty.");
            }

            return new
            {
                processorId = procId,
                baseboardId = bbId
            };
        }

        private string RunCommand(string fileName, string arguments)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process == null) throw new Exception($"Failed to start {fileName}");
            
            process.WaitForExit();
            if (process.ExitCode != 0) throw new Exception($"{fileName} exited with code {process.ExitCode}");
            
            return process.StandardOutput.ReadToEnd();
        }
    }
}
