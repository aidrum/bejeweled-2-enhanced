namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int InputLayoutDirection; // Widget +0x84
    public int BoardInputWidth=320; // +0x108
    public int TutorialStep; // +0xe5c
    public List<NativePoint> TutorialSteps {get;}=[]; // +0xe50 vector

    // ARMv7 0x00082034, in-scope mobile board input. The absent Puzzle board
    // has a separate row/backdrop path which is intentionally not restored.
    public void MouseDown(int x,int y,int clicks,Action<OriginalDialogRequest> showDialog,bool smartSelection=true)
    {
        if(PauseCount!=0){Unpause(true);return;}
        if(HintRow!=-1 || ResumeDelay>0)return;
        PointerHeld=true;
        if(GameState==14 || GameState==15)return;
        if(InputLayoutDirection==1)x=Math.Min(x,unchecked(SpawnOffset100+BoardInputWidth-1));
        MouseDownX=x;MouseDownY=y;
        x=unchecked(x-SpawnOffset100);y=unchecked(y-SpawnOffset104);
        if(GameState==6 || GameState==7 || GameState==9 || GameState==10)return;
        if(clicks<1)
        {
            if(!InTutorialMode){SelectedPiece=null;DirtyRequests=unchecked(DirtyRequests+1);}
            return;
        }
        CPieceBej2? hit=null;
        for(int i=0;i<64;i++)if(Grid[i] is {} candidate && candidate.ContainsPoint(x,y)){hit=candidate;break;}
        if(EditSpecialGems)
        {
            if(ReferenceEquals(hit,SelectedPiece) && hit is not null)hit.Color=hit.Color<6?unchecked(hit.Color+1):0;
            else if(!ReferenceEquals(hit,SelectedPiece))SelectedPiece=hit;
            return;
        }
        if(SelectedPiece is null)
        {
            SwapStep=BitConverter.SingleToInt32Bits(1f);
            if(hit is null)return;
            CPieceBej2 selected=hit;
            if(!InTutorialMode)
            {
                // Host preference bypasses only native nearby-match assistance.
                if(smartSelection && BestPointerSwap(hit)<3)
                {
                    int longest=-1;CPieceBej2? assisted=null;
                    for(int row=hit.Row-1;row<=hit.Row+1;row++)for(int col=hit.Col-1;col<=hit.Col+1;col++)
                    {
                        if(row<0 || row>=8 || col<0 || col>=8 || Grid[row*8+col] is not {} nearby || !nearby.ContainsPoint(x,y,30))continue;
                        int length=BestPointerSwap(nearby);
                        if(length>longest && length>2){assisted=nearby;longest=length;}
                    }
                    if(assisted is not null)selected=assisted;
                }
            }
            else if(!AdvancePointerTutorial(selected.Col,selected.Row,"Please select the piece indicated under the CLICK HERE arrow.",showDialog))return;
            SelectPointerPiece(selected);return;
        }
        if(GameState!=1)return;
        CPieceBej2 current=SelectedPiece;
        int dx=unchecked(x-(int)(current.X+20f)),dy=unchecked(y-(int)(current.Y+20f));
        if(GravityInverted)dy=unchecked(-dy);
        int absX=NativeAbs(dx),absY=NativeAbs(dy),largest=Math.Max(absX,absY),smallest=Math.Min(absX,absY);
        int targetX=current.Col,targetY=current.Row;
        if(largest<73)
        {
            if(smallest<23 && largest>17)
            {
                if(absY<absX)targetX=unchecked(targetX+(dx<0?-1:1));
                else targetY=unchecked(targetY+(dy<0?-1:1));
            }
        }
        else
        {
            if(!InTutorialMode && TutorialNeeded(0))
            {
                PointerDialog("You must select two gems that are adjacent to each other.",showDialog);
                if(LevelNumber>0)MarkTutorialSeen(0);
            }
            SwapStep=BitConverter.SingleToInt32Bits(1f);
            if(hit is not null){SelectPointerPiece(hit);return;}
        }
        if(InTutorialMode && !AdvancePointerTutorial(targetX,targetY,"Please tap the location indicated by the TAP HERE arrow.",showDialog))return;
        BeginSwap(current,unchecked(targetX-current.Col),unchecked(targetY-current.Row));
        SelectedPiece=null;DirtyRequests=unchecked(DirtyRequests+1);
    }

    private int BestPointerSwap(CPieceBej2 piece)
    {
        int longest=-1;
        foreach(NativePoint direction in NeighborDirections)longest=Math.Max(longest,SwapMatchLength(piece,direction.X,direction.Y));
        return longest;
    }
    private bool AdvancePointerTutorial(int col,int row,string message,Action<OriginalDialogRequest> showDialog)
    {
        if(TutorialStep>=TutorialSteps.Count)return false;
        if(TutorialSteps[TutorialStep]!=new NativePoint(col,row)){PointerDialog(message,showDialog);return false;}
        SelectionFade=1f;SelectionReturnFade=0;TutorialStep=unchecked(TutorialStep+1);return true;
    }
    private void PointerDialog(string body,Action<OriginalDialogRequest> showDialog)
    {
        var dialog=new OriginalDialogRequest(27,body,1002,"OK");ActiveDialogId=dialog.Id;DialogRequests.Add(dialog);showDialog(dialog);
    }
    private void SelectPointerPiece(CPieceBej2 piece)
    {
        SelectionFrame=0;SelectedPiece=piece;DirtyRequests=unchecked(DirtyRequests+1);
        SoundEvents.Add(new("SOUND_SELECT",SoundPan(unchecked((int)piece.X+20))));
    }

    // ARMv7 0x00060f58, 0x00060f68. The drag callback is 0x0006966c.
    public void MouseUp()=>PointerHeld=false;
    public void MouseMove(int x,int y){}
}
