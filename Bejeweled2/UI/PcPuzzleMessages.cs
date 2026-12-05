using Microsoft.Xna.Framework;

namespace Sexy;

// PC completion0x5a9979, persistent instructions/color0x5a2d15 and
// EffectOverlay0x5b524c/0x5b7cda/0x5b59b2. User-requested presentation
// adaptation: shared PC Huge/mobile Text resources fit the mobile layout.
public sealed class PcPuzzleMessages:IDisposable
{
    private Font Huge=>Res.FONT_HUGE;
    private Font Caption=>Res.FONT_TEXT; // Same resource as Classic's Level1.
    private float CaptionScale=>Math.Min(1f,300f/Caption.StringWidth("UNDO some of your moves with the UNDO button or"));
    private string? tutorialText;
    private IReadOnlyList<NativeTextLine> tutorialLines=[];
    private readonly ImageFont rainbowCaption;
    private readonly ActiveFontLayer rainbowMain;
    public PcPuzzleMessages()
    {
        // FONT_TEXT's MAIN has ColorAdd RGB255, forcing white regardless of
        // tint. Override only this instance's active fill layer; retain its
        // original bitmap/metrics/shadow and leave the shared font unchanged.
        rainbowCaption=new((ImageFont)Caption);
        rainbowMain=rainbowCaption.mActiveLayerList.Single(l=>l.mBaseFontLayer.mLayerName=="MAIN");
    }
    // PC and mobile spring/damping/alpha update constants agree. Retain the
    // PC base scale and placement while drawing at mobile font dimensions.
    private readonly NativeBoardAnnouncement animation=new();
    private string title="";
    public void Reset()=>animation.Active=false;
    // Only the three regular-planet titles emitted by PC0x5a9979.
    public void ShowCompletion(int solvedCount)
    {
        string text=solvedCount>=5?"COMPLETE!":solvedCount>=4?"WARP READY":"SOLVED!";
        title=text;animation.Start(Huge.StringWidth(text),80);
        animation.Scale=.73f;if(text=="WARP READY")animation.Scale*=.8f;
    }
    // PC ButtonDepress0x5ad347 schedules+0x1764=75; Update0x5ab4d7
    // emits GO! with duration0 when it reaches zero after tutorial Continue.
    public void ShowGo(){title="GO!";animation.Start(Huge.StringWidth(title),0);animation.Scale=.73f;}
    public void Update(CBoardBej2State board)
    {animation.Update(board.PauseCount,board.AppDialogCount);if(board.DoubleUpdateMode)animation.Update(board.PauseCount,board.AppDialogCount);}
    public void DrawTutorial(Graphics g,CBoardBej2State board,string text)
    {
        float scale=CaptionScale;
        if(text!=tutorialText)
        {
            tutorialText=text;
            tutorialLines=NativePlainText.Compose(text,(int)(300f/scale),Caption.StringWidth,Caption.CharWidthKern,Caption.GetAscent(),Caption.GetLineSpacing()).Lines;
        }
        foreach(var line in tutorialLines)
            DrawCentered(g,Caption,line.Text,board.SpawnOffset100+10+(line.X+Caption.StringWidth(line.Text)*.5f)*scale,
                board.SpawnOffset104+10+line.Baseline*scale,scale,scale,Color.White);
    }
    public void Draw(Graphics g,CBoardBej2State board,int solvedCount,bool solved,bool stuck,bool hasSolution,bool tutorial,bool final)
    {
        if(board.FieldB8!=1||board.PauseCount>0)return;
        const float fit=320f/672f;
        float cx=board.SpawnOffset100+160,top=board.SpawnOffset104;
        if(final)
        {
            const string text="GALAXY COMPLETED";float scale=Math.Min(1f,300f/Huge.StringWidth(text));
            DrawCentered(g,Huge,text,cx,top+165,scale,scale,Color.White);return;
        }
        if(tutorial)return;
        if(!solved&&!stuck){if(title=="GO!")DrawAnnouncement(g,board);return;}
        uint rgb=NativeColorMath.HslToArgb((int)(board.Tick*2.5)%255,200,200-(int)(Math.Cos(board.Tick*.03)*-40));
        Color color=solved?new Color((int)(rgb>>16&255),(int)(rgb>>8&255),(int)(rgb&255)):Color.White;
        rainbowMain.mSolidColor=color;
        Font captionFont=solved?rainbowCaption:Caption;
        // One scale for every caption, using the longest native line. This
        // retains mobile font proportions and keeps recovery text on-board.
        float captionScale=CaptionScale;
        void Line(string text,int pcY)=>DrawCentered(g,captionFont,text,cx,top+(pcY-55)*fit,captionScale,captionScale,color);
        if(solved)
        {
            if(solvedCount>=5)Line("Press WARP to advance to the next planet!",170);
            else if(solvedCount>=4)
            {Line("Press WARP to advance to the next planet or",148);Line("beat the last puzzle for complete victory!",173);}
            else Line(board.InputLayoutDirection==1?"Select a new puzzle pod from the left":"Select a new puzzle pod from above",170);
        }
        else
        {
            Line("No more moves can be made.",150);
            Line("UNDO some of your moves with the UNDO button or",200);
            Line(board.InputLayoutDirection==1?"RESET by clicking the indicated pod to the left.":"RESET by tapping the indicated pod above.",230);
            if(hasSolution)Line("Press HINT any time you are stuck on a puzzle!",290);
        }
        if(solved)DrawAnnouncement(g,board);
    }
    private void DrawAnnouncement(Graphics g,CBoardBej2State board)
    {
        if(!animation.Active)return;
        const float fit=320f/672f;
        float cx=board.SpawnOffset100+160,top=board.SpawnOffset104;
        float factor=animation.Spring*animation.Scale;
        float sx=(1f+animation.Distortion*4f)*factor;
        float height=(Huge.GetHeight()-animation.Distortion*Huge.GetHeight()*1.8f)*factor;
        float sy=Math.Max(6,height)/Huge.GetHeight();
        // Retain the PC overlay center relative to the adapted grid; the
        // shared PC font exposes mobile logical metrics with original texels.
        float centerY=top+(245-55)*fit;
        DrawCentered(g,Huge,title,cx,centerY+(Huge.GetAscent()-Huge.GetHeight()*.5f)*sy,sx,sy,new Color(255,255,255,(int)(animation.Alpha*255f)));
    }
    private static void DrawCentered(Graphics g,Font font,string text,float cx,float baseline,float sx,float sy,Color color)
    {
        if(sx<=0||sy<=0)return;
        Matrix absolute=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*Matrix.CreateScale(sx,sy,1)*Matrix.CreateTranslation(g.mTransX+cx,g.mTransY+baseline,0);
        // Font glyphs are CPU-clipped before the GPU transform. Preserve the
        // inherited clip in unscaled coordinates, as with the PC bomb font.
        TRect clip=g.mClipRect;Matrix inverse=Matrix.Invert(absolute);
        Vector2[] corners=[new(clip.mX,clip.mY),new(clip.mX+clip.mWidth,clip.mY),new(clip.mX,clip.mY+clip.mHeight),new(clip.mX+clip.mWidth,clip.mY+clip.mHeight)];
        var points=corners.Select(v=>Vector2.Transform(v,inverse)).ToArray();
        int left=(int)Math.Floor(points.Min(v=>v.X)),top=(int)Math.Floor(points.Min(v=>v.Y)),right=(int)Math.Ceiling(points.Max(v=>v.X)),bottom=(int)Math.Ceiling(points.Max(v=>v.Y));
        g.PushState();g.mClipRect=new(left,top,right-left,bottom-top);var transform=new XnaTransform2D(absolute);
        Graphics.PushTransform(ref transform,true);
        try{g.SetDrawMode(0);g.SetFont(font);g.SetColor(color);g.DrawString(text,-font.StringWidth(text)/2,0);}
        finally{Graphics.PopTransform();g.PopState();}
    }
    public void Dispose()=>rainbowCaption.Dispose();
}
