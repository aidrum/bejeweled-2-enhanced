using Microsoft.Xna.Framework.Graphics;

namespace Sexy;

// Platform boundary in leaderboard rebuild0xc2f78: UIImage imageWithData,
// then0xbb118/0xbb080 copy the original-sized premultiplied RGBA pixels.
// No avatar download, resizing or network service is introduced.
public static class OriginalBlitzAvatar
{
    public static Image? Decode(byte[] bytes)
    {
        Texture2D? texture=null;
        try
        {
            using var stream=new MemoryStream(bytes,false);
            texture=Texture2D.FromStream(GlobalStaticVars.g.GraphicsDevice,stream);
            var pixels=new uint[checked(texture.Width*texture.Height)];texture.GetData(pixels);
            ImageFileLoader.Premultiply(pixels);texture.SetData(pixels);
            var image=new Image(texture);texture=null;return image;
        }
        // UIImage decoding/bitmap allocation can produce nil. Invalid cached
        // image data leaves the native row without an avatar, not a new image.
        catch(Exception error) when(error is InvalidOperationException or ArgumentException)
        {return null;}
        finally{texture?.Dispose();}
    }
}
