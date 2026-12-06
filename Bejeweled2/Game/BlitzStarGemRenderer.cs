using Microsoft.Xna.Framework;

namespace Sexy;

public sealed class BlitzStarGemRenderer
{
    private CBoardBej3State? owner;
    private readonly Dictionary<CPieceBej3State,PlusStarCenterState> centers=[];
    private readonly Dictionary<CPieceBej3State,Contour> contours=[];
    private readonly MTRand random=new(unchecked((uint)Environment.TickCount));
    private sealed record Contour(int Color,PlusStarContourState Glow,PlusStarContourState Stars);
    public void Update(CBoardBej3State board,int steps)
    {
        if(!ReferenceEquals(owner,board)){centers.Clear();contours.Clear();owner=board;}
        var live=new HashSet<CPieceBej3State>(board.Grid.OfType<CPieceBej3State>().Where(p=>p.IsFlagSet(3)));
        foreach(var piece in centers.Keys.Where(p=>!live.Contains(p)).ToArray()){centers.Remove(piece);contours.Remove(piece);}
        foreach(var piece in live)
        {
            if(!centers.TryGetValue(piece,out var state))centers.Add(piece,state=new());
            if(piece.Color is <0 or >6)continue;
            if(!contours.TryGetValue(piece,out var contour)||contour.Color!=piece.Color)
                contours[piece]=contour=new(piece.Color,new(piece.Color,true,random.NextNoAssert()),new(piece.Color,false,random.NextNoAssert()));
            for(int i=0;i<steps;i++)
            {
                state.Update();contour.Stars.Update();
                // NewBottomLaserEffect runs twice per update in BejeweledPlus.
                contour.Glow.Update();contour.Glow.Update();
            }
        }
    }
    public void Draw(Graphics g,CBoardBej3State board,CPieceBej3State piece,double opacity)
    {
        if(piece.Color is <0 or >6)return;
        float x=(int)piece.X+piece.Int(0x18),y=(int)piece.Y+piece.Int(0x1c);
        g.PushState();g.SetDrawMode(0);g.SetColorizeImages(true);
        try
        {
            contours.TryGetValue(piece,out var contour);
            if(contour is not null)DrawContour(g,AndroidArtwork.BlitzStarGlow,contour.Glow,x+20,y+20,opacity);
            g.SetDrawMode(0);
            g.SetColor(new Color(255,255,255,(int)(opacity*255)));
            // BejeweledPlus DrawPiece draws the ordinary, unshadowed gem for
            // flag LASER; all star-specific artwork belongs to its effects.
            var gem=BlitzGemArtwork.Image(NativeAtlasImageIds.Global(0x272a+piece.Color));
            int frame=ReferenceEquals(board.SelectedPiece,piece)?piece.Int(0x238):
                (int)(piece.Float(0x158)*(gem.mNumRows*gem.mNumCols));
            g.DrawImageCel(gem,(int)x,(int)y,Math.Clamp(frame,0,gem.mNumRows*gem.mNumCols-1));
            if(contour is not null)DrawContour(g,AndroidArtwork.BlitzStarSparkle,contour.Stars,x+20,y+20,opacity);
            if(!centers.TryGetValue(piece,out var state))return;
            g.SetDrawMode(1);var star=AndroidArtwork.BlitzStarCenter;
            foreach(var particle in state.Draws())
            {
                var c=particle.Color;g.SetColor(new Color(c.R,c.G,c.B,(int)(c.A*opacity)));
                var matrix=new SexyMatrix3();matrix.m00=particle.Size/star.mWidth;matrix.m11=particle.Size/star.mHeight;matrix.m22=1;
                g.DrawImageMatrix(star,matrix,x+20,y+20);
            }
        }
        finally{g.PopState();}
    }
    private static void DrawContour(Graphics g,Image image,PlusStarContourState state,float x,float y,double opacity)
    {
        g.SetDrawMode(1);
        foreach(var particle in state.Draws())
        {
            var c=particle.Color;g.SetColor(new Color(c.R,c.G,c.B,(int)(c.A*opacity)));
            float sx=particle.Width/image.mWidth,sy=particle.Height/image.mHeight;
            float cos=MathF.Cos(particle.Angle),sin=MathF.Sin(particle.Angle);
            var matrix=new SexyMatrix3{m00=cos*sx,m01=sin*sy,m10=-sin*sx,m11=cos*sy,m22=1};
            g.DrawImageMatrix(image,matrix,x+particle.X,y+particle.Y);
        }
    }
}
