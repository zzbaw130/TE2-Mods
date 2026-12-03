using System;
namespace TE2_Lan.Diagnostics
{
    internal static class JoinFailurePolicy
    {
        internal static bool IsFailureMessage(string message)
        {
            if (message == null) return false;
            if (message.StartsWith("Text.Dialog.Network", StringComparison.Ordinal)) return true;
            switch (message)
            {
                case "Text.Dialog.Net.JoinRoom.FailedBody":
                case "Text.Dialog.Net.JoinRoom.FailedBodyC":
                case "Text.Dialog.Net.JoinRoom.GameUnavailableBody":
                case "Text.Dialog.Net.JoinRoom.GameFull":
                case "Text.Menu.WrongPasswordBody": return true;
                default: return false;
            }
        }
        internal static int TerminalCode(short result, bool nativeSuccess, bool answerReceived)
        {
            if (nativeSuccess) return 0;
            if (result > 0) return result;
            if (result == 0) return FailureText.JoinValidation;
            // -1 is also the helper's sentinel, not proof of Photon InternalServerError.
            return answerReceived ? 0 : FailureText.JoinDeadline;
        }
    }
}
