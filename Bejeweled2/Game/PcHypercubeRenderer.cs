using Microsoft.Xna.Framework;

namespace Sexy;

// Hardware hypercube mesh from PC0x5967d0/0x59df5c, fitted to the mobile
// gem rectangle, using the existing mobile hypercube texture and frame speed.
public sealed class PcHypercubeRenderer
{
    private readonly PcHypercubeAnimation animation=new();
    private readonly TriVertex[,] triangles=new TriVertex[72,3];
    private int lastTick=int.MinValue;
    private float lastStrength;
    public void Draw(Graphics g,float x,float y,float size,int tick,Color color,float strength=1,int? sourceFrame=null,Image? artwork=null)
    {
        var atlas=artwork??Res.IMAGE_WILDCARD_DESTROYER;
        if(tick!=lastTick||strength!=lastStrength){animation.Update(tick,strength);lastTick=tick;lastStrength=strength;}
        int frame=sourceFrame??(tick/6)%(atlas.mNumCols*atlas.mNumRows),n=0;
        var source=atlas.GetCelRect(frame);
        for(int row=0;row<6;row++)for(int col=0;col<6;col++)
        {
            var a=Vertex(row,col);var b=Vertex(row,col+1);var c=Vertex(row+1,col+1);var d=Vertex(row+1,col);
            triangles[n,0]=a;triangles[n,1]=b;triangles[n++,2]=c;
            triangles[n,0]=a;triangles[n,1]=c;triangles[n++,2]=d;
        }
        Graphics.PremultiplyColour(ref color);
        // The explicit color is premultiplied like the framework's image
        // path. This call preserves the caller's draw/colorization state.
        var previousMode=g.GetDrawMode();
        g.DrawTrianglesTex(atlas,triangles,n,color,Graphics.DrawMode.DRAWMODE_NORMAL);
        g.SetDrawMode(previousMode);
        TriVertex Vertex(int row,int col)
        {
            var p=animation.Points[row*7+col];
            return new(x+p.X*size/84f,y+p.Y*size/84f,
                (source.mX+col*source.mWidth/6f)/atlas.mWidth,(source.mY+row*source.mHeight/6f)/atlas.mHeight);
        }
    }
}
