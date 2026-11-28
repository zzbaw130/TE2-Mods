using System;
using UnityEngine;
namespace TE2_Qol
{
    internal struct NativePanelGeometry
    {
        internal Rect Body, HeaderFill, TopEdge;
        internal float Border, Header;
        internal static NativePanelGeometry Calculate(Rect frame, Rect source, Rect packed, Vector2 offset, float borderPixels, float headerPixels)
        {
            float scale = frame.width / source.width;
            float topTrim = Math.Max(0f, source.height - packed.height - offset.y) * scale;
            var r = new NativePanelGeometry();
            r.Body = Rect.MinMaxRect(frame.xMin + offset.x * scale, frame.yMin + offset.y * scale,
                frame.xMax - Math.Max(0f, source.width-packed.width-offset.x)*scale, frame.yMax-topTrim);
            r.Border = Math.Min(borderPixels*scale, Math.Min(r.Body.width,r.Body.height)*0.5f);
            r.Header = Math.Min(headerPixels*scale,r.Body.height-r.Border);
            r.TopEdge = new Rect(r.Body.xMin,frame.yMax-r.Border,r.Body.width,r.Border);
            r.HeaderFill = Rect.MinMaxRect(r.Body.xMin,r.Body.yMax-r.Header,r.Body.xMax,r.TopEdge.yMin);
            return r;
        }
    }
}
