using System;
using System.Text;
using System.Text.RegularExpressions;
namespace TE2_Lan.Diagnostics
{
    internal enum FailureSource { Unknown, Client, Transport, Platform, Operation }
    internal sealed class Failure
    {
        internal int Code, Operation, Attempt, Repeats = 1;
        internal FailureSource Source;
        internal string Detail, Region, Server, Phase, Protocol;
        internal double At;
        internal bool Presented, AutoMatchMiss;
    }
    // A disconnect callback must not erase a server rejection in the same attempt.
    internal sealed class FailureHistory
    {
        internal Failure Last { get; private set; }
        internal int Attempt { get; private set; }
        internal void Reset() { Last = null; Attempt = 0; }
        internal void BeginAttempt() { Attempt++; }
        internal void Succeed(bool joinedRoom)
        {
            // Returning to Master after a failed room join is not a successful join.
            if (Last == null || joinedRoom || Last.Operation < 225 || Last.Operation > 227) Last = null;
        }
        internal bool Capture(Failure value)
        {
            value.Attempt = Attempt;
            if (Last != null && Last.Attempt == Attempt)
            {
                if (value.Source < Last.Source) return false;
                if (value.Source == Last.Source && value.Code == Last.Code && value.Operation == Last.Operation) return false;
                value.Repeats = Last.Repeats;
                value.Presented = Last.Presented;
            }
            else if (Last != null && !Last.Presented && Last.Code == value.Code && Last.Source == value.Source)
                value.Repeats = Last.Repeats + 1;
            Last = value;
            return true;
        }
        internal Failure Recent(double now)
        {
            return Last != null && (!Last.Presented || now - Last.At <= 60) && now >= Last.At ? Last : null;
        }
        internal bool ShouldShow(double now)
        {
            var value = Recent(now);
            return value != null && !value.Presented && !value.AutoMatchMiss && now - value.At >= 1;
        }
    }
    internal static class FailureText
    {
        internal const int ConnectDeadline = -10001, JoinDeadline = -10002, JoinNotSent = -10003, JoinValidation = -10004, WrongPassword = -10005;
        internal static bool IsConnectionOperation(int op)
        {
            return op == 217 || op == 220 || (op >= 225 && op <= 227) || op == 229 || op == 230 || op == 231;
        }
        internal static bool IsTransportFailure(int code)
        {
            return code == 1022 || code == 1023 || code == 1026 || (code >= 1039 && code <= 1043);
        }
        internal static string ReasonKey(Failure value)
        {
            if (value.Source == FailureSource.Platform) return "Reason.Platform";
            switch (value.Code)
            {
                case JoinDeadline: return "Reason.JoinTimeout";
                case JoinNotSent: return "Reason.JoinNotSent";
                case JoinValidation: return "Reason.JoinValidation";
                case WrongPassword: return "Reason.Password";
                case 32757: case 1042: return "Reason.Capacity";
                case 32756: return "Reason.Region";
                case 32767: return "Reason.Auth";
                case 32755: return "Reason.CustomAuth";
                case 32753: return "Reason.Ticket";
                case 32765: return "Reason.RoomFull";
                case 32764: return "Reason.RoomClosed";
                case 32758: return "Reason.RoomMissing";
                case 32760: return "Reason.NoMatch";
                case 32766: return "Reason.RoomExists";
                case 32762: return "Reason.ServerFull";
                case 32761: return "Reason.Blocked";
                case 32752: case 32751: return "Reason.ServerPlugin";
                case 32750: case 32749: case 32748: case 32747: case 32746: return "Reason.Rejoin";
                case 32745: return "Reason.Rate";
                case 32744: return "Reason.External";
                case -1: return "Reason.ServerError";
                case -2: case -3: return "Reason.Operation";
                case 1022: return "Reason.Security";
                case 1023: return "Reason.Connect";
                case 1026: case 1039: return "Reason.Socket";
                case 1040: case 1041: case ConnectDeadline: return "Reason.Timeout";
                case 1043: return "Reason.ServerDisconnect";
                default: return "Reason.Unknown";
            }
        }
        internal static string HintKey(Failure value)
        {
            switch (ReasonKey(value))
            {
                case "Reason.Capacity": case "Reason.ServerFull": return "Hint.Capacity";
                case "Reason.RoomFull": case "Reason.RoomClosed": case "Reason.RoomMissing":
                case "Reason.NoMatch": case "Reason.RoomExists": case "Reason.Rejoin": return "Hint.Room";
                case "Reason.Region": return "Hint.Region";
                case "Reason.Auth": case "Reason.CustomAuth": case "Reason.Ticket": case "Reason.Platform": return "Hint.Auth";
                case "Reason.Password": return "Hint.Password";
                case "Reason.JoinNotSent": case "Reason.JoinValidation": return "Hint.Room";
                case "Reason.JoinTimeout": case "Reason.Timeout": case "Reason.Connect": case "Reason.Security": case "Reason.Socket": return "Hint.Network";
                default: return "Hint.Retry";
            }
        }
        internal static string Clean(string value, int limit)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            value = Regex.Replace(value, @"(?i)\b(token|ticket|password|secret|authorization|appid)\s*[:=]\s*[^\s,;]+", "$1=***");
            var result = new StringBuilder();
            foreach (char ch in value)
            {
                if (result.Length >= limit) { result.Append("…"); break; }
                if (char.IsControl(ch)) { result.Append(' '); continue; }
                switch (ch)
                {
                    case '<': result.Append('＜'); break;
                    case '>': result.Append('＞'); break;
                    case '[': result.Append('［'); break;
                    case ']': result.Append('］'); break;
                    default: result.Append(ch); break;
                }
            }
            return result.ToString().Trim();
        }
        internal static string Format(Failure value, string original, Func<string, string> text)
        {
            var body = new StringBuilder();
            if (!string.IsNullOrEmpty(original)) body.Append(original).Append("\n\n");
            body.Append(text(ReasonKey(value)));
            if (value.Code == ConnectDeadline || value.Code == JoinDeadline) body.Append(" (").Append(text("LocalDeadline")).Append(')');
            else if (value.Code != 0 && value.Code != JoinNotSent && value.Code != JoinValidation && value.Code != WrongPassword) body.Append(" (").Append(value.Code).Append(')');
            body.Append('\n').Append(text("Context")).Append(": ")
                .Append(Clean(value.Region, 12)).Append(" / ").Append(Clean(value.Phase, 32));
            if (value.Operation != 0) body.Append(" / Op ").Append(value.Operation);
            if (!string.IsNullOrEmpty(value.Detail)) body.Append('\n').Append(text("ServerReply")).Append(": ").Append(Clean(value.Detail, 160));
            if (value.Repeats > 1) body.Append('\n').AppendFormat(text("Retries"), value.Repeats);
            body.Append('\n').Append(text(HintKey(value)));
            return body.ToString();
        }
    }
}
