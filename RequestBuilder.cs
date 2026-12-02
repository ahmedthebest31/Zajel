using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Zajel
{
    /// <summary>
    /// Turns what the user typed in the form into a curl command line:
    /// query parameters, headers, auth and body all land in the argument list.
    /// </summary>
    public class RequestBuilder
    {
        private string _method = "GET";
        private string _url = "";
        private string _paramsText = "";
        private string _headersText = "";
        private string _bodyText = "";
        private string _authType = "None";
        private string _authToken = "";
        private string _authUser = "";
        private string _authPass = "";
        private int _timeoutSeconds;
        private bool _followRedirects;

        public string Method
        {
            get { return _method; }
            set { _method = (value == null ? "GET" : value.Trim().ToUpperInvariant()); }
        }

        public string Url
        {
            get { return _url; }
            set { _url = (value == null ? "" : value.Trim()); }
        }

        /// <summary>One query parameter per line, written as key=value.</summary>
        public string ParamsText
        {
            get { return _paramsText; }
            set { _paramsText = (value == null ? "" : value); }
        }

        /// <summary>One header per line, written as Key: Value.</summary>
        public string HeadersText
        {
            get { return _headersText; }
            set { _headersText = (value == null ? "" : value); }
        }

        /// <summary>Raw request body. Sent only for methods that carry a body.</summary>
        public string BodyText
        {
            get { return _bodyText; }
            set { _bodyText = (value == null ? "" : value); }
        }

        /// <summary>None, Bearer or Basic.</summary>
        public string AuthType
        {
            get { return _authType; }
            set { _authType = (value == null ? "None" : value.Trim()); }
        }

        public string AuthToken
        {
            get { return _authToken; }
            set { _authToken = (value == null ? "" : value.Trim()); }
        }

        public string AuthUser
        {
            get { return _authUser; }
            set { _authUser = (value == null ? "" : value.Trim()); }
        }

        public string AuthPass
        {
            get { return _authPass; }
            set { _authPass = (value == null ? "" : value); }
        }

        /// <summary>--max-time in seconds. Zero means no timeout.</summary>
        public int TimeoutSeconds
        {
            get { return _timeoutSeconds; }
            set { _timeoutSeconds = value < 0 ? 0 : value; }
        }

        /// <summary>Adds -L so curl follows redirects.</summary>
        public bool FollowRedirects
        {
            get { return _followRedirects; }
            set { _followRedirects = value; }
        }

        public bool MethodAllowsBody
        {
            get { return _method == "POST" || _method == "PUT" || _method == "PATCH" || _method == "DELETE"; }
        }

        public bool HasBody
        {
            get { return MethodAllowsBody && _bodyText.Trim().Length > 0; }
        }

        /// <summary>
        /// Parses the params box. Every non-empty line must be key=value.
        /// Throws FormatException naming the line number when it is not.
        /// </summary>
        public List<KeyValuePair<string, string>> ParseParams()
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            string[] lines = SplitLines(_paramsText);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0)
                {
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    throw new FormatException(L.T(K.ParamsLineFormat, i + 1));
                }
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                if (key.Length == 0)
                {
                    throw new FormatException(L.T(K.ParamsLineNoName, i + 1));
                }
                list.Add(new KeyValuePair<string, string>(key, value));
            }
            return list;
        }

        /// <summary>
        /// Parses the headers box. Every non-empty line must be Key: Value.
        /// Throws FormatException naming the line number when it is not.
        /// </summary>
        public List<KeyValuePair<string, string>> ParseHeaders()
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            string[] lines = SplitLines(_headersText);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0)
                {
                    continue;
                }
                int colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    throw new FormatException(L.T(K.HeadersLineFormat, i + 1));
                }
                string key = line.Substring(0, colon).Trim();
                string value = line.Substring(colon + 1).Trim();
                if (key.Length == 0)
                {
                    throw new FormatException(L.T(K.HeadersLineNoName, i + 1));
                }
                list.Add(new KeyValuePair<string, string>(key, value));
            }
            return list;
        }

        /// <summary>The URL with the query string applied, encoded properly.</summary>
        public string BuildFullUrl()
        {
            string url = _url;
            List<KeyValuePair<string, string>> ps = ParseParams();
            if (ps.Count == 0)
            {
                return url;
            }

            StringBuilder sb = new StringBuilder(url);
            if (url.IndexOf('?') < 0)
            {
                sb.Append('?');
            }
            else if (!url.EndsWith("?") && !url.EndsWith("&"))
            {
                sb.Append('&');
            }

            for (int i = 0; i < ps.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append('&');
                }
                sb.Append(Uri.EscapeDataString(ps[i].Key));
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(ps[i].Value));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Builds the final header list: the user's headers plus the auth header
        /// when the Auth tab asks for one.
        /// </summary>
        public List<KeyValuePair<string, string>> BuildHeaders()
        {
            List<KeyValuePair<string, string>> list = ParseHeaders();
            if (_authType == "Bearer" && _authToken.Length > 0)
            {
                list.Add(new KeyValuePair<string, string>("Authorization", "Bearer " + _authToken));
            }
            else if (_authType == "Basic" && _authUser.Length > 0)
            {
                string pair = _authUser + ":" + _authPass;
                string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(pair));
                list.Add(new KeyValuePair<string, string>("Authorization", "Basic " + encoded));
            }
            return list;
        }

        /// <summary>
        /// Builds the curl argument list.
        /// bodyFilePath null means preview only: the body argument shows the
        /// placeholder %TEMP%\zajel_body.json instead of a real temp path.
        /// verbose true adds -v so Advanced Mode shows the whole exchange.
        /// </summary>
        public List<string> BuildArguments(string bodyFilePath, bool verbose)
        {
            List<string> args = new List<string>();
            args.Add("-s");
            args.Add("-S");
            args.Add("-i");
            if (verbose)
            {
                args.Add("-v");
            }

            if (_followRedirects)
            {
                args.Add("-L");
            }

            if (_method == "HEAD")
            {
                args.Add("-I");
            }
            else
            {
                args.Add("-X");
                args.Add(_method);
            }

            foreach (KeyValuePair<string, string> header in BuildHeaders())
            {
                args.Add("-H");
                args.Add(header.Key + ": " + header.Value);
            }

            if (HasBody)
            {
                string path = bodyFilePath;
                if (path == null)
                {
                    path = "%TEMP%\\zajel_body.json";
                }
                args.Add("--data-binary");
                args.Add("@" + path);
            }

            if (_timeoutSeconds > 0)
            {
                args.Add("--max-time");
                args.Add(_timeoutSeconds.ToString(CultureInfo.InvariantCulture));
            }

            args.Add(BuildFullUrl());
            return args;
        }

        /// <summary>The command as shown in the preview box, starting with "$ ".</summary>
        public string BuildPreview()
        {
            List<string> args = BuildArguments(null, false);
            StringBuilder sb = new StringBuilder();
            sb.Append("$ curl");
            foreach (string a in args)
            {
                sb.Append(' ');
                sb.Append(Quote(a));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Windows quoting for one argument: wraps in double quotes when needed and
        /// escapes inner quotes and trailing backslashes the way the C runtime expects.
        /// </summary>
        public static string Quote(string value)
        {
            if (value == null)
            {
                value = "";
            }

            bool needsQuotes = value.Length == 0;
            for (int i = 0; i < value.Length && !needsQuotes; i++)
            {
                char c = value[i];
                if (c == ' ' || c == '\t' || c == '"' || c == '&' || c == '|' || c == '<' ||
                    c == '>' || c == '^' || c == '%' || c == '(' || c == ')')
                {
                    needsQuotes = true;
                }
            }
            if (!needsQuotes)
            {
                return value;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in value)
            {
                if (c == '\\')
                {
                    backslashes++;
                    sb.Append(c);
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashes + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    backslashes = 0;
                    sb.Append(c);
                }
            }
            sb.Append('\\', backslashes);
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>Joins an argument list into the single command line Process.Start wants.</summary>
        public static string JoinArguments(List<string> args)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < args.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(' ');
                }
                sb.Append(Quote(args[i]));
            }
            return sb.ToString();
        }

        private static string[] SplitLines(string text)
        {
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }
    }
}
