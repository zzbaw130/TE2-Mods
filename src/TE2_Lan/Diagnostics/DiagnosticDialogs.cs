using System;
using System.Collections.Generic;
using UnityEngine;
namespace TE2_Lan.Diagnostics
{
    internal static class DiagnosticDialogs
    {
        private sealed class State
        {
            internal Failure Failure;
            internal Vector2 AnchorMin, AnchorMax, Pivot, Size, Position;
            internal int Font, Min, Max, LastFont;
            internal bool BestFit;
            internal HorizontalWrapMode Horizontal;
            internal VerticalWrapMode Vertical;
            internal TextAnchor Alignment;
            internal Rect Area, LastParent;
            internal string LastText;
        }
        private static readonly Dictionary<T17DialogBox, State> States = new Dictionary<T17DialogBox, State>();
        internal static bool IsNetwork(ErrorDialogHandler.Type code, string message)
        {
            switch (code)
            {
                case ErrorDialogHandler.Type.PlatformDisconnected: case ErrorDialogHandler.Type.PhotonDisconnected:
                case ErrorDialogHandler.Type.DisconnectedDuringLoad: case ErrorDialogHandler.Type.OnFailedToConnectToPhoton:
                case ErrorDialogHandler.Type.InviteFailedToGoOnline: case ErrorDialogHandler.Type.InviteFailedToConnect:
                case ErrorDialogHandler.Type.InviteJoinFailed: case ErrorDialogHandler.Type.InviteRoomFull:
                case ErrorDialogHandler.Type.RequestingAuthKeysFailed: case ErrorDialogHandler.Type.AuthKeyChangeFailed:
                case ErrorDialogHandler.Type.DirectoryServiceFailure: case ErrorDialogHandler.Type.Kicked: return true;
            }
            return JoinFailurePolicy.IsFailureMessage(message);
        }
        internal static Failure Select(ErrorDialogHandler.Type code, string message)
        {
            if (message == "Text.Menu.WrongPasswordBody")
                return ConnectionDiagnostics.Snapshot(FailureSource.Client, FailureText.WrongPassword, 0, string.Empty);
            if (code == ErrorDialogHandler.Type.PlatformDisconnected || code == ErrorDialogHandler.Type.RequestingAuthKeysFailed
                || code == ErrorDialogHandler.Type.AuthKeyChangeFailed)
                return ConnectionDiagnostics.Snapshot(FailureSource.Platform, 0, 0, string.Empty);
            if (code == ErrorDialogHandler.Type.InviteRoomFull)
                return ConnectionDiagnostics.Snapshot(FailureSource.Operation, 32765, 226, string.Empty);
            if (code == ErrorDialogHandler.Type.Kicked)
                return ConnectionDiagnostics.Snapshot(FailureSource.Transport, 1043, 0, string.Empty);
            // Do not attribute a platform directory error to a stale Photon error.
            if (code == ErrorDialogHandler.Type.DirectoryServiceFailure)
                return ConnectionDiagnostics.Snapshot(FailureSource.Unknown, 0, 0, string.Empty);
            return ConnectionDiagnostics.History.Recent(ConnectionDiagnostics.Now) ?? ConnectionDiagnostics.Snapshot(FailureSource.Unknown, 0, 0, string.Empty);
        }
        internal static void Attach(T17DialogBox dialog, Failure failure)
        {
            if (dialog == null || dialog.m_Message == null) return;
            Restore(dialog);
            var text = dialog.m_Message;
            var rect = text.rectTransform;
            var state = new State { Failure = failure, AnchorMin = rect.anchorMin, AnchorMax = rect.anchorMax,
                Pivot = rect.pivot, Size = rect.sizeDelta, Position = rect.anchoredPosition, Font = text.fontSize,
                Min = text.resizeTextMinSize, Max = text.resizeTextMaxSize, BestFit = text.resizeTextForBestFit,
                Horizontal = text.horizontalOverflow, Vertical = text.verticalOverflow, Alignment = text.alignment };
            var root = rect.parent as RectTransform;
            if (root != null && root.rect.width > 0 && root.rect.height > 0)
            {
                Rect area = Bounds(root, rect);
                float gap = dialog.m_ImageObject != null ? Math.Max(0, area.xMin - Bounds(root, dialog.m_ImageObject.rectTransform).xMax) : 0;
                float top = dialog.m_Title != null ? Bounds(root, dialog.m_Title.rectTransform).yMin - gap : area.yMax;
                float bottom = area.yMin;
                bool hasButton = false;
                foreach (var button in new[] { dialog.m_ConfirmButton, dialog.m_DeclineButton, dialog.m_CancelButton })
                {
                    if (button == null || !button.gameObject.activeSelf) continue;
                    float edge = Bounds(root, button.transform as RectTransform).yMax + gap;
                    bottom = hasButton ? Math.Max(bottom, edge) : edge; hasButton = true;
                }
                if (top > bottom) area = Rect.MinMaxRect(area.xMin, bottom, area.xMax, top);
                var parent = root.rect;
                state.Area = new Rect((area.xMin-parent.xMin)/parent.width, (area.yMin-parent.yMin)/parent.height, area.width/parent.width, area.height/parent.height);
            }
            States.Add(dialog, state);
            dialog.OnUpdate += Refresh;
            Refresh(dialog);
        }
        private static Rect Bounds(RectTransform root, RectTransform rect)
        {
            if (rect == null) return new Rect();
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            var first = root.InverseTransformPoint(corners[0]);
            float xMin = first.x, xMax = first.x, yMin = first.y, yMax = first.y;
            for (int i=1; i<4; i++) { var p=root.InverseTransformPoint(corners[i]); xMin=Math.Min(xMin,p.x); xMax=Math.Max(xMax,p.x); yMin=Math.Min(yMin,p.y); yMax=Math.Max(yMax,p.y); }
            return Rect.MinMaxRect(xMin,yMin,xMax,yMax);
        }
        private static void Refresh(T17DialogBox dialog)
        {
            State state;
            if (dialog == null || !States.TryGetValue(dialog, out state) || dialog.m_Message == null) return;
            var text = dialog.m_Message;
            var rect = text.rectTransform;
            var root = rect.parent as RectTransform;
            var parent = root != null ? root.rect : new Rect();
            if (state.LastText == text.text && parent == state.LastParent && text.fontSize == state.LastFont && !text.resizeTextForBestFit) return;
            if (root != null && state.Area.width > 0 && state.Area.height > 0)
            {
                var area = new Rect(parent.xMin+state.Area.x*parent.width, parent.yMin+state.Area.y*parent.height, state.Area.width*parent.width, state.Area.height*parent.height);
                rect.anchorMin = root.pivot; rect.anchorMax = root.pivot; rect.pivot = new Vector2(0,1);
                rect.sizeDelta = area.size; rect.anchoredPosition = new Vector2(area.xMin,area.yMax);
            }
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = TextAnchor.MiddleLeft;
            if (text.font != null)
            {
                var area = rect.rect.size;
                for (int size = Math.Max(1,state.Font); size >= 1; size--)
                {
                    text.fontSize = size;
                    var settings = text.GetGenerationSettings(area); settings.resizeTextForBestFit = false;
                    float height = text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text,settings)/text.pixelsPerUnit;
                    if (height <= area.y || size == 1) break;
                }
            }
            state.LastText = text.text; state.LastParent = parent; state.LastFont = text.fontSize; text.SetVerticesDirty();
        }
        internal static void MarkShown(T17DialogBox dialog)
        {
            State state;
            if (dialog != null && States.TryGetValue(dialog, out state)) state.Failure.Presented = true;
        }
        internal static void Restore(T17DialogBox dialog)
        {
            State state;
            if (ReferenceEquals(dialog,null) || !States.TryGetValue(dialog,out state)) return;
            States.Remove(dialog);
            if (dialog == null) return;
            dialog.OnUpdate -= Refresh;
            var text = dialog.m_Message;
            if (text == null) return;
            var rect=text.rectTransform; rect.anchorMin=state.AnchorMin; rect.anchorMax=state.AnchorMax; rect.pivot=state.Pivot;
            rect.sizeDelta=state.Size; rect.anchoredPosition=state.Position;
            text.resizeTextForBestFit=state.BestFit; text.resizeTextMinSize=state.Min; text.resizeTextMaxSize=state.Max;
            text.fontSize=state.Font; text.horizontalOverflow=state.Horizontal; text.verticalOverflow=state.Vertical; text.alignment=state.Alignment;
        }
        internal static void RestoreAll()
        {
            foreach (var dialog in new List<T17DialogBox>(States.Keys)) Restore(dialog);
        }
    }
}
