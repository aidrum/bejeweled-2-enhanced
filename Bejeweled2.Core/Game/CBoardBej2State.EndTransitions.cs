namespace Sexy;

public sealed partial class CBoardBej2State
{
    public bool FieldA4; // +0xa4
    public bool Field33E0; // +0x33e0, original alternate game-over destination.
    public bool HasTransitionImage; // Managed ownership of native +0xcc8.
    public double TransitionImageAlpha; // +0x3478
    public int TransitionY,TransitionTextureOffset; // +0x3468,+0x346c

    // ARMv7 0x000624f8. Callback destinations are native app 0x00036794(1)
    // and 0x000380a8. Their actual menu/results behavior is ported separately.
    public void UpdateGameOver(Action showResults,Action alternateDestination)
    {
        DirtyRequests=unchecked(DirtyRequests+1);
        Field3494=Math.Max(Field3494-.02f,0f);
        if(GameOverWait<1)
        {
            bool complete=true;
            foreach(CPieceBej2? piece in Grid)
            {
                if(piece is null)continue;
                piece.X+=piece.Float(0x18);piece.Y+=piece.FallVelocity;
                float velocity=piece.FallVelocity+.046875f;
                piece.Float(0xc,piece.Float(0xc)+piece.Float(0x20));
                piece.Float(0x20,piece.Float(0x20)+.15f);
                piece.Float(0x24,piece.Float(0x24)+piece.Float(0x28));
                piece.FallVelocity=velocity+.01171875f;
                if(piece.Y<unchecked(BoardHeight+40))complete=false;
            }
            if(complete)
            {
                if(Field33E0)alternateDestination();
                else if(FieldB8==1)
                {
                    FieldA4=false;GameState=7;DirtyRequests=unchecked(DirtyRequests+1);showResults();
                }
            }
            return;
        }
        GameOverWait=unchecked(GameOverWait-1);
        if(GameOverWait==0){FieldA4=true;TimerWarning=false;SoundEvents.Add(new("SOUND_EXPLODE",0));}
        if(Tick%6!=0 && GameOverWait!=0)return;
        foreach(CPieceBej2? piece in Grid)
        {
            if(piece is null)continue;
            piece.X=unchecked(piece.Col*40-4+(int)(GlobalRandom.Next()%9));
            piece.Y=unchecked(piece.Row*40-4+(int)(GlobalRandom.Next()%9));
            if(GameOverWait==0)
            {
                piece.FallVelocity=(float)(((int)(GlobalRandom.Next()%8)-6)*.75);
                piece.Float(0x18,(float)(((int)(GlobalRandom.Next()%7)-3)*.75));
            }
        }
    }

    // ARMv7 0x00064930. Native image virtual calls are host adapters; the
    // alpha/random/position/level/reset order stays inside this routine.
    public void UpdateLevelTransition(Action<double> setImageAlpha,Action disposeImage)
    {
        TransitionImageAlpha-=.015;
        if(TransitionImageAlpha<0)
        {
            TransitionImageAlpha=0;
            if(HasTransitionImage){disposeImage();HasTransitionImage=false;}
        }
        else if(HasTransitionImage)setImageAlpha(TransitionImageAlpha);
        if((Tick&3)==0)TransitionTextureOffset=(int)(GlobalRandom.Next()%128);
        DirtyRequests=unchecked(DirtyRequests+1);
        TransitionY=unchecked(TransitionY+3);
        if(TransitionY<=BoardHeight)return;
        LevelDisplayNumber=unchecked(LevelNumber+1);Field3474=100;InitializePieces();
    }
}
