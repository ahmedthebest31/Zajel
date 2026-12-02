using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Zajel
{
    /// <summary>What one pasted curl command turned into.</summary>
    public class CurlImportResult
    {
        public bool Succeeded;
        public string Error = "";
        public string Method = "GET";
        public string Url = "";
        public string HeadersText = "";
        public string BodyText = "";
        public string AuthType = "None";
        public string AuthUser = "";
        public string AuthPass = "";
        public int TimeoutSeconds;
        public bool FollowRedirects;
        public readonly List<string> Ignored = new List<string>();

        /// <summary>Arabic sentence listing the flags that were dropped, or empty.</summary>
        public string IgnoredNote()
        {
            if (Ignored.Count == 0)
            {
                return "";
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Ignored.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }
                sb.Append(Ignored[i]);
            }
            return L.T(K.ImportIgnoredPrefix, sb.ToString());
        }
    }

    /// <summary>
    /// Reads a curl command the way curl itself would: quotes, escapes, line
    /// continuations, and the flags that map onto a field in the window.
    /// </summary>
    public static class CurlImporter
    {
        public static CurlImportResult Parse(string command)
        {
            CurlImportResult result = new CurlImportResult();

            if (command == null || command.Trim().Length == 0)
            {
                result.Succeeded = false;
                result.Error = L.T(K.ImportNoCommand);
                return result;
            }

            List<string> tokens = ExpandCombinedFlags(Tokenize(command));
            if (tokens.Count == 0)
            {
                result.Succeeded = false;
                result.Error = L.T(K.ImportNoCommand);
                return result;
            }

            int index = 0;
            if (tokens[0] == "$" || tokens[0] == ">")
            {
                index++;
            }
            if (index < tokens.Count && IsCurlName(tokens[index]))
            {
                index++;
            }

            List<string> headers = new List<string>();
            List<string> bodies = new List<string>();
            string method = "";

            while (index < tokens.Count)
            {
                string token = tokens[index];

                if (token == "--")
                {
                    index++;
                    if (index < tokens.Count && result.Url.Length == 0)
                    {
                        result.Url = tokens[index];
                        index++;
                    }
                    continue;
                }

                if (token == "-X" || token == "--request")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    method = value.ToUpperInvariant();
                    continue;
                }

                if (token == "-H" || token == "--header")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    headers.Add(value);
                    continue;
                }

                if (token == "-d" || token == "--data" || token == "--data-raw" ||
                    token == "--data-binary" || token == "--data-ascii" || token == "--data-urlencode")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    if (value.StartsWith("@", StringComparison.Ordinal))
                    {
                        string path = value.Substring(1);
                        try
                        {
                            bodies.Add(File.ReadAllText(path));
                        }
                        catch (IOException)
                        {
                            result.Ignored.Add(L.T(K.ImportIgnoredFile, path));
                        }
                        catch (UnauthorizedAccessException)
                        {
                            result.Ignored.Add(L.T(K.ImportIgnoredFile, path));
                        }
                    }
                    else
                    {
                        bodies.Add(value);
                    }
                    continue;
                }

                if (token == "-u" || token == "--user")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    int colon = value.IndexOf(':');
                    result.AuthType = "Basic";
                    if (colon < 0)
                    {
                        result.AuthUser = value;
                        result.AuthPass = "";
                    }
                    else
                    {
                        result.AuthUser = value.Substring(0, colon);
                        result.AuthPass = value.Substring(colon + 1);
                    }
                    continue;
                }

                if (token == "-A" || token == "--user-agent")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    headers.Add("User-Agent: " + value);
                    continue;
                }

                if (token == "-e" || token == "--referer")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    headers.Add("Referer: " + value);
                    continue;
                }

                if (token == "-m" || token == "--max-time")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    int seconds;
                    if (int.TryParse(value, out seconds) && seconds > 0)
                    {
                        result.TimeoutSeconds = seconds;
                    }
                    continue;
                }

                if (token == "--url")
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    if (result.Url.Length == 0)
                    {
                        result.Url = value;
                    }
                    continue;
                }

                if (token == "-I" || token == "--head")
                {
                    method = "HEAD";
                    index++;
                    continue;
                }

                if (token == "-L" || token == "--location")
                {
                    result.FollowRedirects = true;
                    index++;
                    continue;
                }

                if (IsIgnoredValueFlag(token))
                {
                    string value = Next(tokens, ref index, token, result);
                    if (value == null)
                    {
                        return result;
                    }
                    result.Ignored.Add(token);
                    continue;
                }

                if (IsSilentFlag(token))
                {
                    index++;
                    continue;
                }

                if (token.StartsWith("-", StringComparison.Ordinal))
                {
                    result.Ignored.Add(token);
                    index++;
                    continue;
                }

                if (result.Url.Length == 0)
                {
                    result.Url = token;
                    index++;
                    continue;
                }

                result.Ignored.Add(token);
                index++;
            }

            if (result.Url.Length == 0)
            {
                result.Succeeded = false;
                result.Error = L.T(K.ImportNoUrl);
                return result;
            }

            if (method.Length == 0)
            {
                method = bodies.Count > 0 ? "POST" : "GET";
            }
            result.Method = method;

            StringBuilder headerText = new StringBuilder();
            foreach (string header in headers)
            {
                headerText.AppendLine(header);
            }
            result.HeadersText = headerText.ToString().TrimEnd();

            StringBuilder bodyText = new StringBuilder();
            for (int i = 0; i < bodies.Count; i++)
            {
                if (i > 0)
                {
                    bodyText.Append('&');
                }
                bodyText.Append(bodies[i]);
            }
            result.BodyText = bodyText.ToString();

            result.Succeeded = true;
            return result;
        }

        private static string Next(List<string> tokens, ref int index, string flag, CurlImportResult result)
        {
            index++;
            if (index >= tokens.Count)
            {
                result.Succeeded = false;
                result.Error = L.T(K.ImportMissingValue, flag);
                return null;
            }
            string value = tokens[index];
            index++;
            return value;
        }

        private static bool IsCurlName(string token)
        {
            string lower = token.ToLowerInvariant();
            return lower == "curl" || lower == "curl.exe" || lower.EndsWith("\\curl.exe", StringComparison.Ordinal);
        }

        /// <summary>
        /// Flags that take a value we have no field for, such as -o out.txt. Their
        /// value is consumed so it can never be mistaken for the URL.
        /// </summary>
        private static bool IsIgnoredValueFlag(string token)
        {
            switch (token)
            {
                case "-o":
                case "--output":
                case "-b":
                case "--cookie":
                case "-c":
                case "--cookie-jar":
                case "-x":
                case "--proxy":
                case "-U":
                case "--proxy-user":
                case "-w":
                case "--write-out":
                case "-T":
                case "--upload-file":
                case "-F":
                case "--form":
                case "--resolve":
                case "--interface":
                case "--limit-rate":
                case "--cacert":
                case "--capath":
                case "--cert":
                case "--key":
                case "--cert-type":
                case "--key-type":
                case "--connect-timeout":
                case "--retry":
                case "--retry-delay":
                case "--max-redirs":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Short flags that take a value: -X POST, -H "A: b", -o out.txt.</summary>
        private static bool IsValueFlagChar(char c)
        {
            return c == 'o' || c == 'd' || c == 'H' || c == 'X' || c == 'u' || c == 'A' ||
                   c == 'e' || c == 'm' || c == 'b' || c == 'x' || c == 'w' || c == 'T' ||
                   c == 'F' || c == 'c' || c == 'U';
        }

        /// <summary>Short flags that take no value: -s -S -i -v -k -f -N -g -L.</summary>
        private static bool IsSilentFlagChar(char c)
        {
            return c == 's' || c == 'S' || c == 'i' || c == 'v' || c == 'k' || c == 'f' ||
                   c == 'N' || c == 'g' || c == 'L' || c == '#';
        }

        /// <summary>
        /// Rewrites bundled short flags the way curl reads them: -sS becomes -s -S,
        /// -XPOST becomes -X POST, and -oout.txt becomes -o out.txt.
        /// </summary>
        private static List<string> ExpandCombinedFlags(List<string> tokens)
        {
            List<string> result = new List<string>();

            foreach (string token in tokens)
            {
                if (token.Length > 2 && token[0] == '-' && token[1] != '-')
                {
                    List<string> expanded = new List<string>();
                    bool understood = true;

                    for (int i = 1; i < token.Length; i++)
                    {
                        char c = token[i];
                        if (IsValueFlagChar(c))
                        {
                            expanded.Add("-" + c);
                            string rest = token.Substring(i + 1);
                            if (rest.Length > 0)
                            {
                                expanded.Add(rest);
                            }
                            break;
                        }
                        if (IsSilentFlagChar(c))
                        {
                            expanded.Add("-" + c);
                            continue;
                        }
                        understood = false;
                        break;
                    }

                    if (understood)
                    {
                        result.AddRange(expanded);
                        continue;
                    }
                }

                result.Add(token);
            }

            return result;
        }

        private static bool IsSilentFlag(string token)
        {
            switch (token)
            {
                case "-s":
                case "--silent":
                case "-S":
                case "--show-error":
                case "-i":
                case "--include":
                case "-v":
                case "--verbose":
                case "-k":
                case "--insecure":
                case "--compressed":
                case "-f":
                case "--fail":
                case "-N":
                case "--no-buffer":
                case "-g":
                case "--globoff":
                case "-#":
                case "--progress-bar":
                case "-G":
                case "--get":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Splits a command line into arguments: whitespace separates, single and
        /// double quotes group, backslash escapes inside double quotes, and a
        /// backslash before a line break is a continuation.
        /// </summary>
        private static List<string> Tokenize(string command)
        {
            List<string> tokens = new List<string>();
            StringBuilder current = new StringBuilder();
            bool pending = false;
            int i = 0;

            while (i < command.Length)
            {
                char c = command[i];

                if (c == '\\' && i + 1 < command.Length && (command[i + 1] == '\n' || command[i + 1] == '\r'))
                {
                    i += 2;
                    continue;
                }

                if (char.IsWhiteSpace(c))
                {
                    if (pending)
                    {
                        tokens.Add(current.ToString());
                        current.Length = 0;
                        pending = false;
                    }
                    i++;
                    continue;
                }

                if (c == '"' || c == '\'')
                {
                    char quote = c;
                    pending = true;
                    i++;
                    while (i < command.Length)
                    {
                        char d = command[i];
                        if (d == '\\' && quote == '"' && i + 1 < command.Length)
                        {
                            current.Append(command[i + 1]);
                            i += 2;
                            continue;
                        }
                        if (d == quote)
                        {
                            i++;
                            break;
                        }
                        current.Append(d);
                        i++;
                    }
                    continue;
                }

                current.Append(c);
                pending = true;
                i++;
            }

            if (pending)
            {
                tokens.Add(current.ToString());
            }
            return tokens;
        }
    }
}
