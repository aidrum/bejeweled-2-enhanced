using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Sexy;

public sealed record PcPuzzleRaster(int Width,int Height,uint[] Pixels)
{
    public double Sample(double x,double y,int channel)
    {
        if(x<0||y<0||x>Width-1||y>Height-1)return 0;
        int ix=(int)x,iy=(int)y,jx=Math.Min(ix+1,Width-1),jy=Math.Min(iy+1,Height-1);
        double fx=x-ix,fy=y-iy;
        double A(int px,int py)=>(Pixels[py*Width+px]>>channel)&255;
        return (A(ix,iy)*(1-fx)+A(jx,iy)*fx)*(1-fy)+(A(ix,jy)*(1-fx)+A(jx,jy)*fx)*fy;
    }
}

// PC0x5d1777 caches rotated DomeMask alpha over IrisDoor RGB, mirroring
// the left half. Draw0x5d2004 adds the two clipped rotating dome slivers.
// This retains a native-sized dynamic cache; all source art is in Game2.
public sealed class PcPuzzleWarpCover:IDisposable
{
    public Image Image {get;}
    private readonly Texture2D texture;
    private readonly PcPuzzleRaster mask,dome,sliver,sphere;
    private readonly uint[] pixels=new uint[67*67];
    private float previous=float.NaN;
    public PcPuzzleWarpCover(PcPuzzleSprites sprites)
    {
        mask=sprites.Raster("domeMask");dome=sprites.Raster("dome");sliver=sprites.Raster("domeSliver");sphere=sprites.Raster("warpBackground");
        texture=new(GlobalStaticVars.g.GraphicsDevice,67,67,false,SurfaceFormat.Color);Image=new(texture);
    }
    public void Update(float open)
    {
        if(previous==open)return;previous=open;
        double angle=open*3.14159f,c=Math.Cos(angle),s=Math.Sin(angle);
        double rightAngle=3.141590118408203-angle,rc=Math.Cos(rightAngle),rs=Math.Sin(rightAngle);
        double opacity=Math.Min((1.0-open)*6.0,1.0);
        for(int y=0;y<67;y++)for(int x=0;x<67;x++)
        {
            int mirrored=x<33?x:66-x;double dx=mirrored-33,dy=y-33;
            double a=mask.Sample(49+c*dx-s*dy,49+s*dx+c*dy,24)/255*opacity;
            double ec=x<33?c:rc,es=x<33?s:rs;
            double ex=33+ec*(x-33)-es*dy,ey=33+es*(x-33)+ec*dy;
            double ea=sliver.Sample(ex,ey,24)/255*opacity;
            double alpha=ea+a*(1-ea);
            double silhouette=sphere.Sample(x*(sphere.Width-1.0)/66,y*(sphere.Height-1.0)/66,24)/255;
            uint Channel(int channel)=>(uint)Math.Clamp((int)((sliver.Sample(ex,ey,channel)*ea+((dome.Pixels[y*67+x]>>channel)&255)*a*(1-ea))*silhouette),0,255);
            uint aa=(uint)Math.Clamp((int)(alpha*silhouette*255),0,255);
            pixels[y*67+x]=Channel(0)|(Channel(8)<<8)|(Channel(16)<<16)|(aa<<24);
        }
        texture.SetData(pixels);
    }
    public void Dispose()=>Image.Dispose();
}
