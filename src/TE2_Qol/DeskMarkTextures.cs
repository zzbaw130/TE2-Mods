using System;
using System.Collections.Generic;
using UnityEngine;

namespace TE2_Qol
{
    // Desk spritesheets are small and shared by many desks. Read each source once;
    // keep one variant per source/local player, rebuilding only on a style change.
    internal static class DeskMarkTextures
    {
        private static readonly Dictionary<Texture2D,Color32[]> Sources=new Dictionary<Texture2D,Color32[]>();
        private static readonly Dictionary<Player,Palette> Players=new Dictionary<Player,Palette>();
        private static readonly HashSet<Texture2D> Failed=new HashSet<Texture2D>();

        internal static Palette For(Player player,Color color,int strength)
        {
            Palette palette;
            if(!Players.TryGetValue(player,out palette))Players.Add(player,palette=new Palette(color,strength));
            else if(palette.Color!=color||palette.Strength!=strength)
            {palette.Clear();palette.Color=color;palette.Strength=strength;}
            return palette;
        }

        internal static void Forget(Player player)
        {Palette palette;if(Players.TryGetValue(player,out palette)){palette.Clear();Players.Remove(player);}}

        internal static void Clear()
        {foreach(var palette in Players.Values)palette.Clear();Players.Clear();Sources.Clear();Failed.Clear();}

        internal static Color32 Recolor(Color32 source,Color color,int strength)
        {
            // Preserve HSV value (the brightest source channel), rather than
            // multiplying blue by the very small blue component of brown wood.
            float value=Math.Max(source.r,Math.Max(source.g,source.b))/255f;
            Color original=source;
            Color32 result=Color.Lerp(original,new Color(color.r*value,color.g*value,color.b*value,original.a),strength/100f);
            result.a=source.a;return result;
        }

        private static Color32[] Read(Texture2D source)
        {
            Color32[] pixels;if(Sources.TryGetValue(source,out pixels))return pixels;
            {
                // This Unity version has no public isReadable property. A small
                // GPU readback works for imported sprites with CPU reading disabled.
                var previous=RenderTexture.active;bool previousWrite=GL.sRGBWrite;
                var temp=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                Texture2D copy=null;
                try
                {
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    Graphics.Blit(source,temp);RenderTexture.active=temp;
                    copy=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
                    copy.ReadPixels(new Rect(0,0,source.width,source.height),0,0,false);
                    pixels=copy.GetPixels32();
                }
                finally
                {
                    GL.sRGBWrite=previousWrite;RenderTexture.active=previous;
                    RenderTexture.ReleaseTemporary(temp);if(copy!=null)UnityEngine.Object.Destroy(copy);
                }
            }
            Sources.Add(source,pixels);return pixels;
        }

        internal sealed class Palette
        {
            internal Color Color;internal int Strength;
            private readonly Dictionary<Texture2D,Texture2D> Textures=new Dictionary<Texture2D,Texture2D>();
            internal Palette(Color color,int strength){Color=color;Strength=strength;}
            internal Texture2D Get(Texture2D source)
            {
                if(source==null||Failed.Contains(source))return null;
                Texture2D texture;if(Textures.TryGetValue(source,out texture))return texture;
                Color32[] pixels;
                try{pixels=Read(source);}
                catch(Exception error)
                {
                    Failed.Add(source);Plugin.Log.LogWarning("[desk marks] native texture retained after readback failure: "+source.name+" "+error.Message);
                    return null;
                }
                var output=new Color32[pixels.Length];
                for(int i=0;i<pixels.Length;i++)output[i]=Recolor(pixels[i],Color,Strength);
                texture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
                texture.name="TE2_DeskMark";texture.hideFlags=HideFlags.HideAndDontSave;
                texture.filterMode=source.filterMode;texture.wrapMode=source.wrapMode;
                texture.SetPixels32(output);texture.Apply(false,true);
                Textures.Add(source,texture);return texture;
            }
            internal void Clear(){foreach(var texture in Textures.Values)if(texture!=null)UnityEngine.Object.Destroy(texture);Textures.Clear();}
        }
    }
}
