using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    // 原图顶部有透明裁边且没有闭合顶框。直接按原生像素绘制，保留页签拼接坐标。
    internal sealed class NativePanelGraphic : MaskableGraphic
    {
        private Sprite _source;
        private float _border, _header;
        public override Texture mainTexture { get { return _source != null ? _source.texture : Texture2D.whiteTexture; } }

        internal void Configure(Sprite source, float borderPixels, float headerPixels)
        {
            _source = source; _border = borderPixels; _header = headerPixels; raycastTarget = false; SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_source == null) return;
            Rect tex = _source.textureRect;
            var geometry = NativePanelGeometry.Calculate(rectTransform.rect, _source.rect, tex, _source.textureRectOffset, _border, _header);
            Rect body = geometry.Body;
            float[] x = { body.xMin, body.xMin + geometry.Border, body.xMax - geometry.Border, body.xMax };
            float[] y = { body.yMin, body.yMin + geometry.Border, body.yMax - geometry.Header, body.yMax };
            float[] u = { tex.xMin, tex.xMin + _border, tex.xMax - _border, tex.xMax };
            float[] v = { tex.yMin, tex.yMin + _border, tex.yMax - _header, tex.yMax };
            // 图集顶行实际 alpha=0；从标题带内部取样，先铺满标题区，再叠原生细节。
            for (int col = 0; col < 3; col++)
                Quad(vh, x[col], geometry.HeaderFill.yMin, x[col+1], geometry.HeaderFill.yMax,
                    u[col], tex.yMax-_header*0.5f, u[col+1], tex.yMax-_header*0.5f);
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    Quad(vh, x[col], y[row], x[col + 1], y[row + 1], u[col], v[row], u[col + 1], v[row + 1]);
            for (int col = 0; col < 3; col++)
            {
                // 延续顶部标题底色和侧框，最上沿复用底边并翻转 UV。
                Quad(vh, x[col], geometry.TopEdge.yMin, x[col + 1], geometry.TopEdge.yMax,
                    u[col], tex.yMin + _border, u[col + 1], tex.yMin);
            }
        }

        private void Quad(VertexHelper vh, float left, float bottom, float right, float top,
            float u0, float v0, float u1, float v1)
        {
            if (right <= left || top <= bottom) return;
            float tw = _source.texture.width, th = _source.texture.height;
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(left, bottom), color, new Vector2(u0 / tw, v0 / th));
            vh.AddVert(new Vector3(left, top), color, new Vector2(u0 / tw, v1 / th));
            vh.AddVert(new Vector3(right, top), color, new Vector2(u1 / tw, v1 / th));
            vh.AddVert(new Vector3(right, bottom), color, new Vector2(u1 / tw, v0 / th));
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
