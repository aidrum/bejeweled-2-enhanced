namespace Sexy;

public enum NativeBoardDrawPass { Board,Hud,Controls }
public sealed record NativeBoardTransformDraw(NativeBoardDrawPass Pass,NativeMatrix3 Transform,int TranslateX=0,int TranslateY=0);
public readonly record struct NativeTextureVertex(float X,float Y,float U,float V);
public readonly record struct NativeTextureTriangle(NativeTextureVertex A,NativeTextureVertex B,NativeTextureVertex C);

public sealed partial class CBoardBej2State
{
    public int BoardInputHeight=320; // Native +0x10c, companion to +0x108 width.
    // Native 0x00072184, in-scope non-Puzzle path. Returns the original three
    // pushed matrices and local graphics translations in call order. Drawing
    // services remain in the MonoGame host; +0x3494 is a native Draw mutation.
    public IReadOnlyList<NativeBoardTransformDraw> BuildDroppingDraws(Func<NativeMatrix3>? matrixFactory=null)
    {
        // Shared native arrival transform also supplies the adapted PC Puzzle HUD.
        NativeMatrix3 Matrix()=>matrixFactory?.Invoke()??new();
        int cx=NativeAppWidth/2,cy=NativeAppHeight/2,half=BoardInputWidth/2;
        float remaining=1f-BoardFade;
        float shift=(remaining*remaining)*1024f;
        Field3494=0;
        NativeMatrix3 board=Matrix();board.Translate(-half,-half);board.Scale(1,1);board.Rotate(-(remaining*.4f));
        board.Translate(cx+(float)((half+unchecked((int)shift+SpawnOffset100)*480.0*.0009765625)-cx),
            cy+(float)((half+SpawnOffset104*480.0*.0009765625)-cy));
        NativeMatrix3 hud=Matrix();hud.Translate(-64,-64);hud.Scale(1,1);hud.Rotate(-(remaining*-.5f));
        hud.Translate(cx+(float)((64+((int)(remaining*-600f+0f))*480.0*.0009765625)-cx),cy+(float)(75.25-cy));
        NativeMatrix3 controls=Matrix();controls.Translate(-50,-50);controls.Scale(1,1);controls.Rotate(-(float)((double)remaining*-.6));
        controls.Translate(cx+(float)((50+unchecked(12-(int)(remaining*400f))*480.0*.0009765625)-cx),cy+(float)(108.59375-cy));
        return [new(NativeBoardDrawPass.Board,board,-SpawnOffset100,-SpawnOffset104),
            new(NativeBoardDrawPass.Hud,hud),new(NativeBoardDrawPass.Controls,controls,-5,-58)];
    }

    // The 450 backdrop triangles at the beginning of native 0x000725a4.
    public IReadOnlyList<NativeTextureTriangle> BuildWhirlpoolBackdropDraws()
    {
        var result=new List<NativeTextureTriangle>(450);
        for(int row=0;row<15;row++)for(int col=0;col<15;col++)
        {
            NativeTextureVertex a=Vertex(row,col),b=Vertex(row,col+1),c=Vertex(row+1,col),d=Vertex(row+1,col+1);
            result.Add(new(a,b,d));result.Add(new(a,d,c));
        }
        return result;
        NativeTextureVertex Vertex(int row,int col)
        {
            int at=(row*16+col)*36;
            return new(WhirlpoolMesh.Float(at),WhirlpoolMesh.Float(at+4),WhirlpoolMesh.Float(at+20),WhirlpoolMesh.Float(at+24));
        }
    }

    // Native 0x000725a4 rotating cover/sheet passes, before the foreground
    // matrices. The BLACK_HOLE atlas entry is five manually addressed cells.
    public IReadOnlyList<NativeGemDraw> BuildBlackHoleDraws()
    {
        if(!(TransitionImageAlpha>0))return [];
        var result=new List<NativeGemDraw>(3);
        int cx=NativeAppWidth/2,cy=NativeAppHeight/2;
        result.Add(new(0x2f62b4,cx-64,cy-64,new(0,0,128,128),new(255,255,255,(int)(TransitionImageAlpha*255.0)),false));
        int frame=(int)Field3470,next=frame==4?0:unchecked((frame+1)*128);
        double fraction=(double)(Field3470-frame);
        int firstAlpha=(int)((TransitionImageAlpha*255.0)*(1.0-fraction)),secondAlpha=(int)((fraction*TransitionImageAlpha)*255.0);
        if(unchecked((uint)(firstAlpha-1))<255)result.Add(new(0x2f62b0,cx-64,cy-64,new(unchecked(frame*128),0,128,128),new(255,255,255,firstAlpha),true,true,Field3480));
        if(unchecked((uint)(secondAlpha-1))<255)result.Add(new(0x2f62b0,cx-64,cy-64,new(next,0,128,128),new(255,255,255,secondAlpha),true,true,Field3480));
        return result;
    }

    // Remaining native 0x000725a4 matrices. Zero progress draws the board
    // directly; the HUD and controls still use their own rotating matrices.
    public IReadOnlyList<NativeBoardTransformDraw> BuildWhirlpoolForegroundDraws(Func<NativeMatrix3>? matrixFactory=null)
    {
        // The PC Puzzle host also uses this translated board transform for
        // its adapted mobile Warp presentation; its own HUD remains separate.
        NativeMatrix3 Matrix()=>matrixFactory?.Invoke()??new();
        var result=new List<NativeBoardTransformDraw>(3);
        double progress=WhirlpoolCurveProgress;
        float remaining=(float)(1.0-progress),wave=(float)Math.Sin(progress*3.14159*.5);
        int cx=NativeAppWidth/2,cy=NativeAppHeight/2;
        NativeMatrix3 board=Matrix();
        if(progress!=0)
        {
            Field3494=0;
            board.Translate(-(BoardInputWidth/2),-(BoardInputHeight/2));board.Scale(remaining,remaining);board.Rotate(-(float)(progress*5.0));
            int halfWidth=(BoardInputWidth-(BoardInputWidth>>31))>>1,halfHeight=(BoardInputHeight-(BoardInputHeight>>31))>>1;
            board.Translate(cx+(halfWidth-cx)*remaining,cy+(halfHeight-cy)*remaining);
        }
        result.Add(new(NativeBoardDrawPass.Board,board));
        float wobble=wave*-300f;
        NativeMatrix3 hud=Matrix();hud.Translate(-100,-100);hud.Scale(remaining,remaining);hud.Rotate(-(float)(progress*-6.0));
        hud.Translate(cx+(float)(((100+((int)(wobble+0f))*480.0*.0009765625)-cx)*(double)remaining),
            cy+(float)(((100+unchecked(4-(int)(wave*400f))*480.0*.0009765625)-cy)*(double)remaining));
        result.Add(new(NativeBoardDrawPass.Hud,hud));
        NativeMatrix3 controls=Matrix();controls.Translate(-50,-50);controls.Scale(remaining,remaining);controls.Rotate(-(float)(progress*-4.0));
        controls.Translate(cx+(float)(((50+((int)(12f+wobble))*480.0*.0009765625)-cx)*(double)remaining),
            cy+(float)(((50+((int)(wave*600f+125f))*480.0*.0009765625)-cy)*(double)remaining));
        result.Add(new(NativeBoardDrawPass.Controls,controls,-5,-58));
        return result;
    }
}
