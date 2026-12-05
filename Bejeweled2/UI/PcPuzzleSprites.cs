using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// All added Puzzle artwork and original thumbnail caches share Game2.
public sealed class PcPuzzleSprites
{
    private readonly Image atlas;
    private readonly Dictionary<string,TRect> regions=[];
    private readonly Dictionary<string,PcPuzzleRaster> rasters=[];
    private readonly TriVertex[,] maskedTriangles=new TriVertex[132,3];
    public PcPuzzleSprites(Image atlas)
    {
        this.atlas=atlas;
        using var json=JsonDocument.Parse(ContentFS.ReadAllBytes("images/Game2.json"));
        foreach(var entry in json.RootElement.EnumerateObject())
        {var a=entry.Value.EnumerateArray().Select(v=>v.GetInt32()).ToArray();regions.Add(entry.Name,new(a[0],a[1],a[2],a[3]));}
        var bits=ImageFileLoader.LoadBits(GlobalStaticVars.g.GraphicsDevice,"images/Game2",out int width,out _);
        foreach(string name in new[]{"warpBackground","domeMask","dome","domeSliver"})
        {
            TRect r=regions[name];var pixels=new uint[r.mWidth*r.mHeight];
            for(int y=0;y<r.mHeight;y++)Array.Copy(bits,(r.mY+y)*width+r.mX,pixels,y*r.mWidth,r.mWidth);
            rasters.Add(name,new(r.mWidth,r.mHeight,pixels));
        }
    }
    public TRect Region(string name)=>regions[name];
    public void Draw(Graphics g,string name,TRect destination)
        =>g.DrawImage(atlas,destination,regions[name]);
    public void DrawPartCentered(Graphics g,string name,TRect source,float x,float y,float scale)
    {var r=regions[name];var m=new SexyMatrix3();m.m00=m.m11=scale;m.m22=1;g.DrawImageMatrix(atlas,m,new(r.mX+source.mX,r.mY+source.mY,source.mWidth,source.mHeight),x,y);}
    public PcPuzzleRaster Raster(string name)=>rasters[name];
    // The original medallion hides vapor beyond the sphere. The cropped UI
    // needs an explicit silhouette, derived from the supplied sphere's alpha.
    public void DrawMasked(Graphics g,string name,float cx,float cy,float scale,Color color,double angle=0,bool additive=false,bool fit=true)
    {
        var mask=rasters["warpBackground"];var r=regions[name];double c=Math.Cos(angle),s=Math.Sin(angle);
        var triangles=maskedTriangles;int count=0;
        for(int y=0;y<mask.Height;y++)
        {
            int left=0,right=mask.Width-1;
            while(left<=right&&(mask.Pixels[y*mask.Width+left]>>24)<=1)left++;
            while(right>=left&&(mask.Pixels[y*mask.Width+right]>>24)<=1)right--;
            if(right<left)continue;
            TriVertex a=Vertex(left,y),b=Vertex(right+1,y),d=Vertex(left,y+1),e=Vertex(right+1,y+1);
            triangles[count,0]=a;triangles[count,1]=b;triangles[count++,2]=d;
            triangles[count,0]=b;triangles[count,1]=e;triangles[count++,2]=d;
        }
        Graphics.PremultiplyColour(ref color);
        g.DrawTrianglesTex(atlas,triangles,count,color,additive?Graphics.DrawMode.DRAWMODE_ADDITIVE:Graphics.DrawMode.DRAWMODE_NORMAL);
        TriVertex Vertex(float x,float y)
        {
            double dx=x-mask.Width*.5,dy=y-mask.Height*.5;
            double nx=fit?dx/mask.Width:dx/r.mWidth,ny=fit?dy/mask.Height:dy/r.mHeight;
            double u=.5+c*nx-s*ny,v=.5+s*nx+c*ny;
            return new(cx+(float)dx*scale,cy+(float)dy*scale,
                (r.mX+(float)Math.Clamp(u*r.mWidth,.5,r.mWidth-.5))/atlas.mWidth,
                (r.mY+(float)Math.Clamp(v*r.mHeight,.5,r.mHeight-.5))/atlas.mHeight);
        }
    }
    public void DrawCentered(Graphics g,string name,float centerX,float centerY,float scale,Color color,double angle=0,bool additive=false)
    {
        var matrix=new SexyMatrix3();float c=(float)Math.Cos(angle)*scale,s=(float)Math.Sin(angle)*scale;
        matrix.m00=c;matrix.m01=-s;matrix.m10=s;matrix.m11=c;matrix.m22=1;
        g.SetColorizeImages(true);g.SetColor(color);g.SetDrawMode(additive?1:0);
        g.DrawImageMatrix(atlas,matrix,regions[name],centerX,centerY);
    }
}
