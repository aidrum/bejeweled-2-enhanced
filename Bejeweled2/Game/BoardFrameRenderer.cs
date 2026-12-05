using Microsoft.Xna.Framework;

namespace Sexy;

// Original Board presentation helpers. Coordinates are the native layout's
// +0x100..+0x11c fields; this adapter does not invent a modern board layout.
public static class BoardFrameRenderer
{
    // 0x00010604, CBoardBej2 virtual slot +0x1c4.
    public static void DrawFrame(Graphics g,int direction,TRect board)
    {
        g.DrawImage(Res.IMAGE_GRID,board.mX,board.mY);
        if(direction==1)
        {
            Image chip=Res.IMAGE_FRAME_CHIP_VERT;
            int quarter=chip.mWidth/4;
            g.DrawImage(chip,board.mX+quarter-chip.mWidth,board.mY,chip.mWidth,board.mHeight);
            g.DrawImage(chip,board.mX+board.mWidth-quarter,board.mY,chip.mWidth,board.mHeight);
        }
        else
        {
            Image chip=Res.IMAGE_FRAME_CHIP_HORIZ;
            int quarter=chip.mHeight/4;
            g.DrawImage(chip,board.mX,board.mY+quarter-chip.mHeight,board.mWidth,chip.mHeight);
            g.DrawImage(chip,board.mX,board.mY+board.mHeight-quarter,board.mWidth,chip.mHeight);
        }
    }

    // 0x0000f934, virtual slot +0x1c8. The narrow original atlas strips are
    // stretched in the native orientation, retaining their asymmetric margins.
    public static void DrawTimerWarning(Graphics g,int direction,TRect board)
    {
        g.SetDrawMode(1);
        if(direction==1)
        {
            Image chip=Res.IMAGE_FRAME_CHIP_WARN_VERT;
            g.DrawImage(chip,board.mX+3-chip.mWidth,board.mY,chip.mWidth,board.mHeight);
            g.DrawImage(chip,board.mX+board.mWidth+12-chip.mWidth,board.mY,chip.mWidth,board.mHeight);
        }
        else
        {
            Image chip=Res.IMAGE_FRAME_CHIP_WARN_HORIZ;
            g.DrawImage(chip,board.mX,board.mY-12,board.mWidth,chip.mHeight);
            g.DrawImage(chip,board.mX,board.mY+board.mHeight-3,board.mWidth,chip.mHeight);
        }
        g.SetDrawMode(0);
    }

    // Native Board::DrawProgress 0x000103cc. Original float truncation and
    // horizontal/vertical paths are preserved; callers supply native fraction.
    public static void DrawProgress(Graphics g,TRect rect,float progress,bool warning)
    {
        bool noFrame=GlobalStaticVars.gSexyAppBase is Bejeweled2App app&&app.SecretCodes.State.NoFrame;
        g.mFastStretch=true;
        if(warning){g.SetColorizeImages(true);g.SetColor(new Color(255,128,128));g.SetDrawMode(1);}
        if(rect.mHeight<rect.mWidth)
        {
            Image fill=Res.IMAGE_BAR_HORZ,top=Res.IMAGE_BAR_HORZ_TOP,shadow=Res.IMAGE_BAR_HORZ_SHADOW;
            int pixels=(int)((rect.mWidth-top.mWidth)*progress);
            if(!noFrame)g.DrawImage(shadow,rect.mX+pixels,rect.mY,rect.mWidth-pixels,shadow.mHeight);
            g.DrawImage(fill,rect.mX,rect.mY,pixels,fill.mHeight);g.DrawImage(top,rect.mX+pixels,rect.mY);
        }
        else
        {
            Image fill=Res.IMAGE_BAR_VERT,top=Res.IMAGE_BAR_VERT_TOP;
            int pixels=(int)((rect.mHeight-top.mHeight)*progress),y=rect.mY+rect.mHeight-pixels;
            if(!noFrame){g.SetColor(new Color(0,0,0,127));g.FillRect(rect.mX,rect.mY,fill.mWidth,rect.mHeight-pixels);}
            g.SetColor(Color.White); // Native Color::White global 0x002f643c.
            g.DrawImage(fill,rect.mX,y,fill.mWidth,pixels);g.DrawImage(top,rect.mX,y-top.mHeight);
        }
        g.SetDrawMode(0);g.SetColorizeImages(false);
    }
}
