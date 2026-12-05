namespace Sexy;

public readonly record struct NativeAnnouncementDraw(NativeSourceRect Destination,NativeSourceRect Source,int Alpha);

// Announcement portion of the app's board-overlay widget. Its separate
// hyperspace, tutorial and Blitz effect regions are not represented here.
public sealed class NativeBoardAnnouncement
{
    public bool Active; // +0x94
    public int TextWidth; // +0x9c
    public float Alpha,Scale,Spring,SpringVelocity,Distortion,DistortionVelocity,Settling; // +0xa0..+0xb8
    public int Delay,AlphaDelay,ScaleDelay,PhaseDelay; // +0xc0..+0xcc

    // Native 0x0001e1bc. Image clearing, font measurement and DrawString are
    // graphics services; the target renders FONT_HUGE at (4,40) into 375x46.
    public void Start(int stringWidth,int duration)
    {
        Active=true;Scale=1;Distortion=1;Delay=30;Alpha=0;DistortionVelocity=0;Settling=0;
        AlphaDelay=unchecked(duration+90);PhaseDelay=60;ScaleDelay=unchecked(duration+60);
        Spring=1;SpringVelocity=.025f;TextWidth=Math.Min(unchecked(stringWidth+16),375);
    }

    // Announcement region of 0x0001d758, reached once (twice for the native
    // accelerated-board flag) by 0x0001e138. All intermediates stay float32.
    public void Update(int boardPauseCount,int appDialogCount)
    {
        if(!Active || boardPauseCount>0 || appDialogCount!=0)return;
        if(Settling<1f)Settling+=.04f;
        float damping=Settling*.01f+.002f;
        float velocity=DistortionVelocity-Distortion*damping;
        velocity*=Settling*-.12f+.975f;
        Distortion+=velocity;DistortionVelocity=velocity;
        if(Math.Abs(Distortion)<.001f && Math.Abs(velocity)<.0001f){Distortion=0;DistortionVelocity=0;}
        if(Delay>0)Delay=unchecked(Delay-1);
        else
        {
            ScaleDelay=unchecked(ScaleDelay-1);PhaseDelay=unchecked(PhaseDelay-1);
            if(PhaseDelay>0)SpringVelocity+=(1.2f-Spring)*.0015f;
            else if(ScaleDelay>0)SpringVelocity+=(1.75f-Spring)*.0015f;
            else SpringVelocity+=(0f-Spring)*.002f;
            Spring+=SpringVelocity;
        }
        if(AlphaDelay>0){Alpha+=.02f;AlphaDelay=unchecked(AlphaDelay-1);if(Alpha>1f)Alpha=1f;}
        else Alpha-=.03f;
        if(Alpha<0f || Spring<=0f)Active=false;
    }

    // Announcement rectangle of 0x0001e3f0; native integer truncation occurs
    // separately for destination size and its center offsets.
    public NativeAnnouncementDraw? Draw(CBoardBej2State board)
        =>Draw(board.PauseCount,board.VisiblePauseCount,board.FieldB8,board.NativeAppWidth,board.NativeAppHeight,
            board.SpawnOffset100,board.SpawnOffset104,board.BoardInputWidth,board.BoardInputHeight);
    public NativeAnnouncementDraw? Draw(CBoardBej3State board)
        =>Draw(board.Int(0xa8),board.Int(0xb0),board.Int(0xb8),board.Int(0x2c),board.Int(0x30),
            board.Int(0x100),board.Int(0x104),board.Int(0x108),board.Int(0x10c));
    private NativeAnnouncementDraw? Draw(int pause,int visiblePause,int state,int appWidth,int appHeight,int x,int y,int boardWidth,int boardHeight)
    {
        if(pause==visiblePause && pause>0)return null;
        if(!Active || unchecked((uint)state)>1)return null;
        float fit=appHeight<appWidth?Spring*.8f:(float)((double)Spring*.67);
        float width=(TextWidth+(Distortion*TextWidth)*3.9f)*fit*Scale;
        float height=((Distortion*46f)*-1.8f+46f)*fit*Scale;
        int h=height<6f?6:(int)height,half=height<6f?3:(int)(height*.5f);
        return new(new(unchecked(x+boardWidth/2-(int)(width*.5f)),
            unchecked(y+boardHeight/2-half),(int)width,h),new(0,0,TextWidth,46),(int)(Alpha*255f));
    }
}
