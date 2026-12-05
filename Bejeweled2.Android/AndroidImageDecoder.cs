using System;
using Android.Graphics;

namespace Bejeweled2.Android;

// Same CPU decode boundary as Peggle/Bookworm. Avoid FromStream -> GPU
// GetData -> SetData during resource loading; the shared loader uploads once.
internal static class AndroidImageDecoder
{
    public static uint[] Decode(byte[] bytes,out int width,out int height)
    {
        width=height=0;
        using var options=new BitmapFactory.Options
        {
            InScaled=false,InPremultiplied=false,
            InPreferredConfig=Bitmap.Config.Argb8888
        };
        if(!OperatingSystem.IsAndroidVersionAtLeast(24))options.InDither=false;
        using var bitmap=BitmapFactory.DecodeByteArray(bytes,0,bytes.Length,options);
        if(bitmap is null)return null;
        width=bitmap.Width;height=bitmap.Height;
        var argb=new int[width*height];bitmap.GetPixels(argb,0,width,0,0,width,height);
        var pixels=new uint[argb.Length];
        for(int i=0;i<argb.Length;i++)
        {
            uint p=unchecked((uint)argb[i]);
            // Straight-alpha ARGB -> SurfaceFormat.Color's packed ABGR.
            pixels[i]=(p&0xff00ff00u)|((p>>16)&0xffu)|((p&0xffu)<<16);
        }
        return pixels;
    }
}
