using System;
using System.Collections.Generic;

namespace Zajel
{
    /// <summary>Every piece of text the interface shows.</summary>
    public enum K
    {
        AppTitle, MethodLabel, UrlLabel, SendButton,
        ParamsTab, HeadersTab, AuthTab, BodyTab,
        AuthTypeLabel, BearerLabel, BasicUserLabel, BasicPassLabel,
        FormatButton, PreviewTitle, CopyButton, StatusReady,
        ModeSimple, ModeAdvanced, ModeAccessible, ResponseAccessible,
        ClearLogButton, LogsFolderButton, OpenLogButton, NewSessionButton,
        LogLabelPrefix, MenuFile, MenuNewSession, MenuImport,
        MenuSaveResponse, MenuOpenLogsFolder, MenuExit, MenuEdit,
        MenuCopyCurl, MenuCopyResponse, MenuToggleMode, MenuClearAll,
        MenuHistory, HistoryEmpty, MenuSettings, MenuTimeout,
        TimeoutNone, TimeoutValue, MenuFollow, MenuAnnounce,
        MenuHelp, MenuAbout, MenuAboutZajel, MenuOpenGitHub, MenuSupport,
        ImportTitle, ImportLabel, TimeoutTitle, TimeoutLabel,
        ButtonOk, ButtonCancel, Imported, ImportedWith,
        SaveTitle, SaveFilter, SavedTo, SaveFailed,
        SaveDenied, NothingToSave, NothingToCopy, ResponseCopied,
        ClipboardBusy, CommandCopied, ModeAdvancedStatus, ModeSimpleStatus,
        FieldsCleared, HistoryRestored, TimeoutCleared, TimeoutSet,
        TimeoutInvalid, FollowOn, FollowOff, AnnounceOn,
        AnnounceOff, UrlRequired, UrlInvalid, TempFileFailed,
        Sending, StatusLine, RequestFailed, UnexpectedError,
        LogWriteFailed, JsonValid, JsonInvalid, NoJson,
        NoLogYet, OpenLogFailed, OpenFolderFailed, ClearLogConfirm,
        ClearLogTitle, LogCleared, ClearLogFailed, LogWriteDenied,
        NewSessionStatus, NewSessionFailed, LogFolderDenied, LogStartFailed,
        BrowserFailed, AnnouncePrefix, AnnounceSuccess, AnnounceFailed,
        HistoryLabel, HistoryFailed, AboutTitle, AboutBody,
        ImportNoCommand, ImportMissingValue, ImportNoUrl, ImportIgnoredPrefix,
        ImportIgnoredFile, CurlMissing, CurlMissingHint, CurlTimeout,
        CurlExitCode, CurlRunFailed, ParamsLineFormat, ParamsLineNoName,
        HeadersLineFormat, HeadersLineNoName
    }

    /// <summary>Looks up the text for a key.</summary>
    public static class L
    {
        private static readonly Dictionary<K, string> En = new Dictionary<K, string>();

        static L()
        {
            Add(K.AppTitle, "Zajel");
            Add(K.MethodLabel, "Method");
            Add(K.UrlLabel, "URL");
            Add(K.SendButton, "Send Request  (Ctrl+Enter)");
            Add(K.ParamsTab, "Params");
            Add(K.HeadersTab, "Headers");
            Add(K.AuthTab, "Auth");
            Add(K.BodyTab, "Body");
            Add(K.AuthTypeLabel, "Type");
            Add(K.BearerLabel, "Bearer token");
            Add(K.BasicUserLabel, "Basic user");
            Add(K.BasicPassLabel, "Basic password");
            Add(K.FormatButton, "Format and validate JSON");
            Add(K.PreviewTitle, "curl command");
            Add(K.CopyButton, "Copy command");
            Add(K.StatusReady, "Ready");
            Add(K.ModeSimple, "Simple view");
            Add(K.ModeAdvanced, "Advanced view");
            Add(K.ModeAccessible, "Display mode");
            Add(K.ResponseAccessible, "Response");
            Add(K.ClearLogButton, "Clear log");
            Add(K.LogsFolderButton, "Logs folder");
            Add(K.OpenLogButton, "Open log");
            Add(K.NewSessionButton, "New session");
            Add(K.LogLabelPrefix, "Current log: {0}");
            Add(K.MenuFile, "File");
            Add(K.MenuNewSession, "New session log");
            Add(K.MenuImport, "Import from cURL");
            Add(K.MenuSaveResponse, "Save response to file");
            Add(K.MenuOpenLogsFolder, "Open logs folder");
            Add(K.MenuExit, "Exit");
            Add(K.MenuEdit, "Edit");
            Add(K.MenuCopyCurl, "Copy cURL command");
            Add(K.MenuCopyResponse, "Copy response");
            Add(K.MenuToggleMode, "Toggle simple and advanced view");
            Add(K.MenuClearAll, "Clear all fields");
            Add(K.MenuHistory, "History");
            Add(K.HistoryEmpty, "No requests in this session yet");
            Add(K.MenuSettings, "Settings");
            Add(K.MenuTimeout, "Request timeout");
            Add(K.TimeoutNone, "Request timeout: none");
            Add(K.TimeoutValue, "Request timeout: {0} s");
            Add(K.MenuFollow, "Follow redirects (-L)");
            Add(K.MenuAnnounce, "Announce result to screen reader");
            Add(K.MenuHelp, "Help");
            Add(K.MenuAbout, "About");
            Add(K.MenuAboutZajel, "About Zajel");
            Add(K.MenuOpenGitHub, "Open GitHub source code");
            Add(K.ImportTitle, "Import from cURL");
            Add(K.ImportLabel, "Paste a curl command here. Zajel splits it into method, URL, headers and body.");
            Add(K.TimeoutTitle, "Request timeout");
            Add(K.TimeoutLabel, "Type the timeout in seconds. Type 0 for a request with no timeout.");
            Add(K.ButtonOk, "OK");
            Add(K.ButtonCancel, "Cancel");
            Add(K.Imported, "Command read and split into the fields");
            Add(K.ImportedWith, "Command read and split, but {0}");
            Add(K.SaveTitle, "Save response to file");
            Add(K.SaveFilter, "Text file (*.txt)|*.txt|JSON file (*.json)|*.json|All files (*.*)|*.*");
            Add(K.SavedTo, "Response saved to {0}");
            Add(K.SaveFailed, "Could not save the file: {0}");
            Add(K.SaveDenied, "Not allowed to write there: {0}");
            Add(K.NothingToSave, "There is no response to save");
            Add(K.NothingToCopy, "There is no response to copy");
            Add(K.ResponseCopied, "Response copied to the clipboard");
            Add(K.ClipboardBusy, "The clipboard is not available right now: {0}");
            Add(K.CommandCopied, "Command copied to the clipboard");
            Add(K.ModeAdvancedStatus, "Advanced view: the full exchange with curl -v");
            Add(K.ModeSimpleStatus, "Simple view: the response body only");
            Add(K.FieldsCleared, "Fields cleared");
            Add(K.HistoryRestored, "Request data put back into the fields");
            Add(K.TimeoutCleared, "Timeout removed. The request stays open until curl finishes");
            Add(K.TimeoutSet, "Timeout set to {0} seconds");
            Add(K.TimeoutInvalid, "Type a whole number, zero or more.");
            Add(K.FollowOn, "Follow redirects is on (-L)");
            Add(K.FollowOff, "Follow redirects is off");
            Add(K.AnnounceOn, "Screen reader announcement is on");
            Add(K.AnnounceOff, "Screen reader announcement is off");
            Add(K.UrlRequired, "Type the URL first.");
            Add(K.UrlInvalid, "The URL is not valid: {0}");
            Add(K.TempFileFailed, "Could not write the body temp file: {0}");
            Add(K.Sending, "Sending...");
            Add(K.StatusLine, "HTTP {0} {1}   |   {2} ms");
            Add(K.RequestFailed, "Request failed   |   {0} ms");
            Add(K.UnexpectedError, "Unexpected error: {0}");
            Add(K.LogWriteFailed, "log not written: {0}");
            Add(K.JsonValid, "JSON is valid and formatted");
            Add(K.JsonInvalid, "The JSON has an error: {0}");
            Add(K.NoJson, "There is no JSON in the body box");
            Add(K.NoLogYet, "The log file does not exist yet: {0}");
            Add(K.OpenLogFailed, "Could not open the log file: {0}");
            Add(K.OpenFolderFailed, "Could not open the logs folder: {0}");
            Add(K.ClearLogConfirm, "This empties the current log file. Other sessions are not touched. Continue?");
            Add(K.ClearLogTitle, "Clear log");
            Add(K.LogCleared, "Log cleared");
            Add(K.ClearLogFailed, "Could not clear the log: {0}");
            Add(K.LogWriteDenied, "Could not write to the log file: {0}");
            Add(K.NewSessionStatus, "New session: {0}");
            Add(K.NewSessionFailed, "Could not start a new session: {0}");
            Add(K.LogFolderDenied, "Could not write to the logs folder: {0}");
            Add(K.LogStartFailed, "Could not start the log file: {0}");
            Add(K.BrowserFailed, "Could not open the browser: {0}");
            Add(K.AnnouncePrefix, "Response status: {0}");
            Add(K.AnnounceSuccess, "{0} in {1} ms");
            Add(K.AnnounceFailed, "Request failed. {0}");
            Add(K.HistoryLabel, "{0}  |  {1}  |  {2}  |  {3} ms");
            Add(K.HistoryFailed, "failed");
            Add(K.AboutTitle, "About Zajel");
            Add(K.AboutBody, "An ultra-lightweight cURL GUI for Windows. It runs on the curl that ships with Windows, with no external libraries, and it stays in the kilobytes.\n\nZajel v{0} - Created by Ahmed Samy (@ahmedthebest31)\nhttps://github.com/ahmedthebest31/Zajel");
            Add(K.MenuSupport, "Support / Donate");
            Add(K.ImportNoCommand, "There is no curl command in the box.");
            Add(K.ImportMissingValue, "{0} needs a value after it.");
            Add(K.ImportNoUrl, "There is no URL in the command. A URL is required.");
            Add(K.ImportIgnoredPrefix, "These options are not supported by the import and were not applied: {0}");
            Add(K.ImportIgnoredFile, "file {0}");
            Add(K.CurlMissing, "curl.exe was not found at {0}");
            Add(K.CurlMissingHint, "Make sure this is Windows 10 version 1803 or newer.");
            Add(K.CurlTimeout, "The request passed {0} seconds and was cancelled.");
            Add(K.CurlExitCode, "curl exited with code {0}.");
            Add(K.CurlRunFailed, "An error occurred while running curl: {0}");
            Add(K.ParamsLineFormat, "Line {0} in Params is not in the right form. It must be key=value");
            Add(K.ParamsLineNoName, "Line {0} in Params has no name before the = sign");
            Add(K.HeadersLineFormat, "Line {0} in Headers is not in the right form. It must be Key: Value");
            Add(K.HeadersLineNoName, "Line {0} in Headers has no header name before the colon");
        }

        private static void Add(K key, string en)
        {
            En[key] = en;
        }

        /// <summary>The string for this key.</summary>
        public static string T(K key)
        {
            string value;
            if (En.TryGetValue(key, out value))
            {
                return value;
            }
            return key.ToString();
        }

        /// <summary>The string for this key, with string.Format applied.</summary>
        public static string T(K key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
