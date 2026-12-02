using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Zajel
{
    /// <summary>Everything one curl run produced.</summary>
    public class CurlResult
    {
        public bool Succeeded;
        public string Error = "";
        public int ExitCode;
        public int StatusCode;
        public string StatusLine = "";
        public string Headers = "";
        public string Body = "";
        public string RawOutput = "";
        public string VerboseOutput = "";
        public long ElapsedMs;
        public string CommandLine = "";

        /// <summary>What Simple Mode shows: body, with the status line when there is no body.</summary>
        public string SimpleView()
        {
            if (!Succeeded)
            {
                return Error;
            }
            if (Body.Length > 0)
            {
                return Body;
            }
            if (RawOutput.Length > 0)
            {
                return RawOutput;
            }
            return StatusLine;
        }

        /// <summary>What Advanced Mode shows: the whole exchange, stderr (verbose) then stdout.</summary>
        public string AdvancedView()
        {
            StringBuilder sb = new StringBuilder();
            if (!Succeeded)
            {
                sb.AppendLine(Error);
                sb.AppendLine();
            }
            if (VerboseOutput.Length > 0)
            {
                sb.AppendLine("===== curl -v (connection, TLS, request and response headers) =====");
                sb.AppendLine(VerboseOutput);
                sb.AppendLine();
            }
            sb.AppendLine("===== response as returned (-i) =====");
            sb.Append(RawOutput);
            return sb.ToString();
        }
    }

    /// <summary>
    /// Runs curl.exe and reads back status line, headers, body and timing.
    /// The JSON body is written to a temp file first and removed when the run ends,
    /// which keeps quotes and Arabic text out of the Windows command line.
    /// </summary>
    public class CurlExecutor
    {
        /// <summary>
        /// Executes one request.
        /// args are the curl arguments already built by RequestBuilder.
        /// bodyFilePath is the temp file to delete afterwards, or null when there is no body.
        /// </summary>
        public CurlResult Execute(string curlPath, List<string> args, string bodyFilePath, string commandLine, int timeoutMs)
        {
            CurlResult result = new CurlResult();
            result.CommandLine = commandLine;

            if (!File.Exists(curlPath))
            {
                result.Succeeded = false;
                result.Error = L.T(K.CurlMissing, curlPath) +
                    Environment.NewLine + L.T(K.CurlMissingHint);
                return result;
            }

            Stopwatch watch = new Stopwatch();
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = curlPath;
                info.Arguments = RequestBuilder.JoinArguments(args);
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WindowStyle = ProcessWindowStyle.Hidden;
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
                info.StandardOutputEncoding = Encoding.UTF8;
                info.StandardErrorEncoding = Encoding.UTF8;

                watch.Start();
                using (Process process = new Process())
                {
                    process.StartInfo = info;
                    process.Start();

                    Task<string> outTask = process.StandardOutput.ReadToEndAsync();
                    Task<string> errTask = process.StandardError.ReadToEndAsync();

                    if (!process.WaitForExit(timeoutMs))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch (InvalidOperationException)
                        {
                            // The process already exited between the timeout and the kill.
                        }
                        watch.Stop();
                        result.ElapsedMs = watch.ElapsedMilliseconds;
                        result.Succeeded = false;
                        result.Error = L.T(K.CurlTimeout, timeoutMs / 1000);
                        return result;
                    }

                    Task.WaitAll(outTask, errTask);
                    watch.Stop();

                    result.RawOutput = outTask.Result;
                    result.VerboseOutput = errTask.Result;
                    result.ExitCode = process.ExitCode;
                    result.ElapsedMs = watch.ElapsedMilliseconds;
                    result.Succeeded = true;

                    Parse(result);
                    if (result.ExitCode != 0 && result.StatusCode == 0)
                    {
                        result.Succeeded = false;
                        result.Error = L.T(K.CurlExitCode, result.ExitCode) +
                            Environment.NewLine + result.VerboseOutput.Trim();
                    }
                }
            }
            catch (Exception ex)
            {
                watch.Stop();
                result.ElapsedMs = watch.ElapsedMilliseconds;
                result.Succeeded = false;
                result.Error = L.T(K.CurlRunFailed, ex.Message);
            }
            finally
            {
                if (bodyFilePath != null)
                {
                    try
                    {
                        if (File.Exists(bodyFilePath))
                        {
                            File.Delete(bodyFilePath);
                        }
                    }
                    catch (IOException)
                    {
                        // A locked temp file is harmless: %TEMP% is cleaned by Windows.
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // Same: nothing the user can act on here.
                    }
                }
            }

            return result;
        }

        /// <summary>Writes the body to a temp file so curl can read it with --data-binary "@path".</summary>
        public string WriteBodyFile(string body)
        {
            string path = Path.Combine(Path.GetTempPath(), "zajel_body_" + Guid.NewGuid().ToString("N") + ".json");
            UTF8Encoding utf8NoBom = new UTF8Encoding(false);
            File.WriteAllText(path, body, utf8NoBom);
            return path;
        }

        /// <summary>Default curl location on Windows 10 and 11.</summary>
        public static string DefaultCurlPath()
        {
            string system = Environment.GetFolderPath(Environment.SpecialFolder.System);
            return Path.Combine(system, "curl.exe");
        }

        private static void Parse(CurlResult result)
        {
            string text = result.RawOutput;
            if (text.Length == 0)
            {
                return;
            }

            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            int statusIndex = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase))
                {
                    statusIndex = i;
                    result.StatusLine = lines[i].Trim();
                }
            }

            if (result.StatusLine.Length > 0)
            {
                string[] parts = result.StatusLine.Split(' ');
                int code;
                if (parts.Length > 1 && int.TryParse(parts[1], out code))
                {
                    result.StatusCode = code;
                }
            }

            int headerStart = statusIndex < 0 ? 0 : statusIndex + 1;
            StringBuilder headers = new StringBuilder();
            int bodyStart = lines.Length;
            for (int i = headerStart; i < lines.Length; i++)
            {
                if (lines[i].Length == 0)
                {
                    bodyStart = i + 1;
                    break;
                }
                headers.AppendLine(lines[i]);
            }

            result.Headers = headers.ToString().TrimEnd();

            StringBuilder body = new StringBuilder();
            for (int i = bodyStart; i < lines.Length; i++)
            {
                if (body.Length > 0)
                {
                    body.Append('\n');
                }
                body.Append(lines[i]);
            }
            result.Body = body.ToString().TrimEnd('\n');
        }
    }
}
