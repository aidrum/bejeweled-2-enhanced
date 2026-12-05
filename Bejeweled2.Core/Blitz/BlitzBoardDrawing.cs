using System.Globalization;

namespace Sexy;

// Graphics/font/resource ownership is supplied by the platform. ImageById is
// the target's resource-ID lookup0xddf9c; ImageSize reads native image bounds.
public sealed record BlitzBoardDrawCalls(Action<int,int> Translate,Action Push,Action Pop,
    Action<int> DrawMode,Action<bool> Colorize,Action<NativeColor> Color,Action<uint> Font,
    Func<uint,string,int> MeasureText,Action<string,int,int> Text,
    Action<uint,int,int> Image,Action<uint,int,int,int> Cel,
    Action<uint,int,int,NativeSourceRect> Region,Action<uint,int,int,int,int> Stretch,
    Action<NativeSourceRect> Clip,Action<NativeSourceRect> Fill,Action<int> DeferOverlay,
    Func<uint,NativePoint> ImageSize,Func<int,uint> ImageById,NativeColor White)
{
    // Host presentation layout only. Zero keeps original ARM coordinates;
    // gameplay, coin progression/retirement and native draw ordering stay intact.
    public int PortraitBottomOffset {get;init;}
}

// Native mutable boost-position array0x2e55b4. This is process-owned data,
// distinct from a board. The original initializer contains six signed -1s.
public sealed class BlitzHudProcessState
{
    public int[] BoostPositions {get;}=[-1,-1,-1,-1,-1,-1];
    public int DrawingMarker {get;set;} // Native static0x2e55ac, reset by0x8d5a0.
}

public sealed partial class CBoardBej3State
{
    // Complete root Draw0x8e1bc. Its shared background and original foreground
    // virtual0x8d5a0 remain required delegates until their host is connected.
    public void DrawNative(NativePoint appSize,BlitzHudProcessState process,BlitzBoardDrawCalls c,
        Action drawBackground,Action drawForeground)
    {
        if(Byte(0x142c)!=0){c.Cel(0x2f618c,0,0,0);Byte(0x142c,0);}
        var transition=CurveAt(0x144);int x=SignedDoubleWord(transition.GetOutVal());
        c.DeferOverlay(1);c.DrawMode(0);c.Colorize(true);c.Color(c.White);drawBackground();
        if(transition.OutMax<transition.OutMin)c.Translate(unchecked(-2*x),0);
        if(unchecked((uint)Int(0xb8))<3)DrawBoostsNative(appSize,process,c);
        if(transition.OutMax<transition.OutMin)c.Translate(unchecked(2*x),0);
        c.Translate(unchecked(-2*x),0);DrawScoreNative(appSize,c);c.Translate(x,0);
        c.Translate(unchecked(2*x),0);drawForeground();c.Translate(unchecked(-x),0);
        Int(0x1668,unchecked(Int(0x1668)+1));Int(0x166c,unchecked(Int(0x166c)+1));
    }

    // Complete boost HUD0x88d38. Do not collapse process-global partial
    // position writes or reorder curve queries/graphics requests.
    public void DrawBoostsNative(NativePoint appSize,BlitzHudProcessState process,BlitzBoardDrawCalls c)
    {
        c.Colorize(true);Alpha();bool landscape=appSize.X>appSize.Y;int[] positions=process.BoostPositions;
        int count=Int(0x1154),y=landscape?210:unchecked(370+c.PortraitBottomOffset);
        if(count==1){positions[0]=landscape?-91:139;positions[1]=y;}
        else if(count==2){positions[0]=landscape?-111:119;positions[1]=y;positions[2]=landscape?-71:159;positions[3]=y;}
        else if(count==3){positions[0]=landscape?-131:99;positions[1]=y;positions[2]=landscape?-91:139;positions[3]=y;positions[4]=landscape?-51:179;positions[5]=y;}
        c.Translate(Int(0x100),Int(0x104));int at=0;
        for(int boost=0;boost<5;boost++)
        {
            if((unchecked((uint)Int(0x114c))&(1u<<boost))==0)continue;
            uint icon=c.ImageById(0x27bc+boost),fill=c.ImageById(0x27b7+boost);
            int dx=boost is 2 or 3?0:1,dy=boost==3?-1:boost==4?0:-2;
            int x=positions[at],py=positions[at+1];uint baseImage=0x2f622c;
            c.Image(baseImage,x,py);Alpha();var b=c.ImageSize(baseImage);var i=c.ImageSize(icon);
            c.Image(icon,unchecked((b.X>>1)-(i.X>>1)+x+dx),unchecked((b.Y>>1)-(i.Y>>1)+py+dy));
            var f=c.ImageSize(fill);float pct=(float)Int(0x1634+boost*4)/(float)Int(0x1648+boost*4);
            int height=SignedFloatWord(pct*(float)f.Y);
            c.Region(fill,unchecked((b.X>>1)-(f.X>>1)+x+dx),unchecked(f.Y+(b.Y>>1)-(f.Y>>1)-height+py+dy),
                new(0,unchecked(f.Y-height),f.X,height));at+=2;
        }
        c.Translate(unchecked(-Int(0x100)),unchecked(-Int(0x104)));c.Colorize(false);
        void Alpha()=>c.Color(new(255,255,255,SignedDoubleWord((1d-CurveAt(0x159c).GetOutVal())*255d*(double)Float(0x1b8)*(double)Float(0x1b4))));
    }

    // Complete score/speed HUD0x8dc64. Its no-front argument is a raw byte.
    public void DrawScoreNative(NativePoint appSize,BlitzBoardDrawCalls c,byte noFront=0)
    {
        bool landscape=appSize.X>appSize.Y;
        if(noFront==0)
        {
            uint font=landscape&&Int(0xd88)>99999999?0x2f6328u:0x2f6320u;
            c.Font(font);string text=GroupedHudNumber(Int(0xd88));c.Color(c.White);
            int width=c.MeasureText(font,text);c.Text(text,unchecked(66-width/2),30);
        }
        c.Push();c.Translate(Int(0x100),Int(0x104));
        if(CurveAt(0xe3c).GetOutVal()!=0d)
        {
            int x=landscape?-136:149,y=landscape?80:-40;
            c.Colorize(true);c.Font(0x2f6328);
            if(Int(0xec8)>0)
            {
                c.Color(new(255,255,255,SignedFloatWord(Float(0x1b8)*255f)));
                var size=c.ImageSize(0x2f6204);c.Stretch(0x2f6204,x,y,size.X,size.Y);
                int value=unchecked((Int(0xec8)+1)*20);if(value>=200)value=200;
                string text="+"+SignedFloatWord((float)value*5f).ToString(CultureInfo.InvariantCulture);
                c.Text(text,unchecked(x+68),unchecked(y+22));
                if(Int(0xec8)>Int(0xd74))Int(0xd74,Int(0xec8));
            }
            c.Colorize(false);
        }
        c.Pop();
    }

    // Original frame0x89714 uses actual app aspect, not the layout enum.
    public void DrawFrameNative(NativePoint appSize,BlitzBoardDrawCalls c)
    {
        var grid=c.ImageSize(0x2f6188);
        if(appSize.X>appSize.Y)
        {
            var chip=c.ImageSize(0x2f62a8);
            c.Stretch(0x2f62a8,unchecked(Int(0x100)+3-chip.X),Int(0x104),chip.X,grid.Y);
            c.Stretch(0x2f62a8,unchecked(Int(0x100)+grid.X-3),Int(0x104),chip.X,grid.Y);
        }
        else
        {
            var chip=c.ImageSize(0x2f62a4);
            c.Stretch(0x2f62a4,Int(0x100),unchecked(Int(0x104)+3-chip.Y),grid.X,chip.Y);
            c.Stretch(0x2f62a4,Int(0x100),unchecked(Int(0x104)+grid.Y-3),grid.X,chip.Y);
        }
    }

    // Overlay0x8a030, including draw-time coin progression and storm tint.
    public void DrawOverlayNative(NativePoint appSize,BlitzBoardDrawCalls c,Action<uint> playSample)
    {
        if(Int(0xb8)==3)return;bool landscape=appSize.X>appSize.Y;
        c.Clip(new(0,0,landscape?480:320,landscape?320:480));c.Translate(Int(0x100),Int(0x104));
        var transition=CurveAt(0x159c);
        if(CoinAnimations.Count!=0||(transition.IsInitialized&&transition.GetOutVal()>0d))
        {DrawCoinBankNative(appSize,c);DrawCoinsNative(appSize,c,playSample);}
        if(LightningStorms.Count!=0||Rare?.Phoenix.Active==true)
        {
            int x=SignedDoubleWord(CurveAt(0x144).GetOutVal());c.Translate(x,0);
            float phase=(float)((double)Tick*0.070312502793967723846435546875d);
            int index=Math.Abs(SignedDoubleWord((double)(phase*4096f)/6.28318d)%4096);
            int shade=SignedFloatWord(NativeBoardTrig.Sin(index)*64f+128f);
            float alpha=Float(0x1b4)*Float(0x1b8);alpha*=128f;
            c.Color(new(shade,shade,shade,SignedFloatWord(alpha)));var grid=c.ImageSize(0x2f6188);
            c.Fill(new(0,0,grid.X,grid.Y));c.Color(c.White);c.Translate(unchecked(-x),0);
        }
    }

    // Complete coin-bank HUD0x89538. All operations marked f32 in the ARM
    // body remain float, including the two separately truncated X terms.
    public void DrawCoinBankNative(NativePoint appSize,BlitzBoardDrawCalls c)
    {
        float opacity=Float(0x1b4)*Float(0x1b8);c.Colorize(true);
        c.Color(new(255,255,255,SignedDoubleWord(CurveAt(0x159c).GetOutVal()*255d*(double)opacity)));
        bool landscape=appSize.X>appSize.Y;int bottom=landscape?0:c.PortraitBottomOffset;
        c.Image(c.ImageById(0x27b4),landscape?-121:110,landscape?220:unchecked(375+bottom));
        string text=GroupedHudNumber(Int(0x1058));c.Font(0x2f6330);int width=c.MeasureText(0x2f6330,text);
        var gauge=c.ImageSize(0x2f6208);float w=gauge.X;
        int half=SignedFloatWord(w*.88f)>>1;
        int x=unchecked(SignedFloatWord(landscape?w*.12f-121f:w*.12f+110f)+half-(width>>1));
        int y=SignedFloatWord((landscape?220f:(float)unchecked(375+bottom))+(float)gauge.Y*.7f);
        c.Text(text,x,y);c.Colorize(false);
    }

    // Complete coin Draw0x891cc. Drawing advances/erases the original8-byte
    // records and transfers100 to displayed coins; this is not an Update.
    public void DrawCoinsNative(NativePoint appSize,BlitzBoardDrawCalls c,Action<uint> playSample)
    {
        float opacity=Float(0x1b4)*Float(0x1b8);c.Colorize(true);
        bool landscape=appSize.X>appSize.Y;int targetX=landscape?-81:150,targetY=landscape?220:unchecked(375+c.PortraitBottomOffset);
        for(int i=0;i<CoinAnimations.Count;)
        {
            var coin=CoinAnimations[i];float phase=coin.Float(0);
            if(!(phase<1.8f))
            {
                CoinAnimations.RemoveAt(i);i=0;Int(0x105c,unchecked(Int(0x105c)+100));
                if(Double(0x1608)>=1d)Double(0x1608,1d);Int(0x1054,unchecked(Int(0x1054)-1));continue;
            }
            c.Pop();int packed=coin.Int(4),x,y;double fade;
            int oldX=unchecked((short)(packed>>16)),oldY=unchecked((short)packed);
            if(phase<.5f)
            {
                if(phase>=.1f&&phase<.14f)playSample(0x2f6364);
                float delta=(phase+phase)*-4f;y=unchecked((short)SignedFloatWord((float)oldY+delta));
                coin.Int(4,unchecked((packed&unchecked((int)0xffff0000))|(ushort)y));x=oldX;fade=1d;
            }
            else if(phase>=.5f&&phase<1.5f)
            {
                float pct=phase-.5f;
                x=SignedFloatWord((float)oldX+(float)unchecked(targetX-oldX)*pct);
                y=SignedFloatWord((float)oldY+pct*(float)unchecked(targetY-oldY));fade=1d;
            }
            else {x=targetX;y=targetY;fade=(double)(1f+(phase-1.5f)/-.2999999523162841796875f);}
            c.Color(new(255,255,255,SignedDoubleWord(CurveAt(0x159c).GetOutVal()*255d*(double)opacity*fade)));
            c.Cel(c.ImageById(0x27b6),x,y,SignedFloatWord(phase*35f)%7);c.Push();coin.Float(0,coin.Float(0)+.04f);i++;
        }
        c.Colorize(false);
    }
    private static string GroupedHudNumber(int value)=>value<0?"":value.ToString("N0",CultureInfo.InvariantCulture);
}
