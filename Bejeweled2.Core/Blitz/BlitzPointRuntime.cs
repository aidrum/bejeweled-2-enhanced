namespace Sexy;

public sealed record BlitzPointDrawCalls(Action Push,Action Pop,Action<bool> Colorize,Action<int> DrawMode,
    Action<uint> Font,Action<NativeColor> Color,Func<uint,string,int> Width,Func<uint,int> Ascent,
    Action<string,int,int> Text);

public sealed partial class BlitzPointData
{
    // Complete Points::Update0xac4f0. Font measurement and pow are platform
    // services. Preserve the original float/double boundaries and old state
    // read: entering fading affects the next update, not the current one.
    public void UpdateNative(Func<uint,string,int> width,Func<double,double,double> pow)
    {
        var p=Storage;p.Int(0x160,unchecked(p.Int(0x160)+1));
        int half=width(FontGlobal,Text)/2;float margin=(float)half*1.5f;
        if(margin+p.Float(4)>1920f)p.Float(4,1920f+(float)half*-1.5f);
        int delay=p.Int(0x54);if(delay>0){p.Int(0x54,unchecked(delay-1));return;}
        float wobble=(float)((double)p.Float(0x174)+.1884955550021835);p.Float(0x174,wobble);
        if((double)wobble>6.283185307179586)p.Float(0x174,(float)((double)wobble-6.283185307179586));
        float wobbleScale=p.Float(0x178)-.005f;p.Float(0x178,wobbleScale<0f?0f:wobbleScale);
        for(int i=0;i<3;i++)Cycle(i).Update();
        int state=p.Int(0x14);float scale=p.Float(0x58),dest=p.Float(0x5c);
        if(state==0)
        {
            float difference=dest-scale,change=difference*p.Float(0x68),sum=p.Float(0x60)+change;
            float velocity=sum*p.Float(0x64);p.Float(0x60,velocity);float next=velocity+scale;
            p.Float(0x58,next<dest?dest:next);
        }
        else
        {
            float alpha=p.Float(0x17c)-.05f,next=scale-.03f;p.Float(0x17c,alpha);p.Float(0x58,next);
            if(next<=0f||alpha<=0f)p.Byte(0x18d,1);
        }
        float y=p.Float(8),ratio=y/50f,oldSpeed=p.Float(0xc);
        double attenuation=pow((double)(ratio>1f?1f:ratio),BitConverter.Int64BitsToDouble(0x3f8eb851e0000000));
        float speed=oldSpeed*(float)attenuation;p.Float(0xc,speed);float nextY=y-speed;p.Float(8,nextY);
        if(p.Byte(0x10)!=0)p.Float(8,nextY<75f?75f:nextY);
        float timer=p.Float(0x2c)-.01f;p.Float(0x2c,timer);if(timer<=0f&&state==0)p.Int(0x14,1);
    }

    // Complete normal Draw0xac028. Native pushes graphics state twice; no
    // scale transform is applied. Keep its three color requests and final
    // raw RGB/original-alpha * fade; do not import Live's extra alpha factor.
    public void DrawNative(BlitzPointDrawCalls calls)
    {
        var p=Storage;if(p.Int(0x54)>0)return;
        calls.Push();calls.Colorize(true);calls.DrawMode(0);calls.Font(FontGlobal);
        int ClampQuarter(int value)=>Math.Max(0,Math.Min(255,Word((float)value*.25f)));
        int limitedAlpha=Math.Min(255,Word(p.Float(0x17c)*255f));
        calls.Color(new(ClampQuarter(p.Int(0x164)),ClampQuarter(p.Int(0x168)),ClampQuarter(p.Int(0x16c)),
            Word((float)limitedAlpha*p.Float(0x190))));
        float faded=p.Float(0x17c)*p.Float(0x190);
        calls.Color(new(255,255,255,Word(faded*255f)));
        int width=calls.Width(FontGlobal,Text),ascent=calls.Ascent(FontGlobal);
        calls.Color(new(p.Int(0x164),p.Int(0x168),p.Int(0x16c),Word((float)p.Int(0x170)*p.Float(0x190))));
        calls.Push();float x=p.Float(4)-(float)(width/2),height=(float)ascent*.2f;
        calls.Text(Text,Word(x),Word(height+p.Float(8)));calls.Pop();calls.Colorize(false);p.Byte(0x18c,1);calls.Pop();
    }
}
