namespace Sexy;

public sealed record BlitzPointConstructorCalls(MTRand GlobalRandom,IReadOnlyList<NativeColor> DefaultCycleColors,
    Action<BlitzPointData,uint,string> PrepareFont);

public sealed partial class BlitzPointData
{
    public static BlitzPointData CreateNative(BlitzPointConstruction request,BlitzPointConstructorCalls calls)
    {var result=new BlitzPointData(new(0x194));result.ConstructNative(request,calls);return result;}

    // Complete Points wrapper0xad36c -> shared body0xac8b4. The native unused
    // Justification argument is retained but does not change the stored X.
    // App/font/string/vector identities adapt to managed references and services;
    // unassigned scalar bytes in supplied storage remain untouched.
    public void ConstructNative(BlitzPointConstruction request,BlitzPointConstructorCalls calls)
    {
        Text="";
        for(int i=0;i<5;i++)Cycle(i).Initialize(calls.DefaultCycleColors);
        Storage.Int(0x164,0);Storage.Int(0x168,0);Storage.Int(0x16c,0);Storage.Int(0x170,255);
        Storage.Byte(0x10,1);Storage.Int(0x54,0);Storage.Byte(0x15c,0);FontGlobal=request.FontGlobal;
        Storage.Float(0x2c,request.Timer);WriteColor(0x164,request.Color);Storage.Int(0x174,0);
        for(int i=0;i<5;i++){Storage.Int(0x3c+i*4,0);Images[i]=null;}
        if(request.Animation<3)
            for(int i=0;i<5;i++)
            {
                int cycle=0x6c+i*0x30;Storage.Float(cycle+0x10,MathF.Abs(RandomFloat(calls.GlobalRandom)));
                CycleColors[i].Clear();WriteColor(cycle,new(0,0,0,0));
            }
        for(int i=0;i<5;i++)Storage.Float(0x80+i*0x30,1.8f);
        NativeColor original=request.Color;
        int Scale(int value,float scale){float product=(float)value*scale;return product<=255f?Word(product):255;}
        NativeColor bright=new(Scale(original.R,1.5f),Scale(original.G,1.5f),Scale(original.B,1.5f),original.A);
        NativeColor dark=new(Scale(original.R,.5f),Scale(original.G,.5f),Scale(original.B,.5f),original.A);
        if(request.Animation==1){CycleColors[1].Add(dark);CycleColors[1].Add(bright);}
        else if(request.Animation==2)
        {
            CycleColors[1].Add(dark);CycleColors[1].Add(bright);Cycle(1).SetPosition(.25f);
            CycleColors[2].Add(dark);CycleColors[2].Add(bright);Cycle(2).SetPosition(.75f);
        }
        else if(request.Animation==0){CycleColors[1].Add(dark);CycleColors[1].Add(dark);}
        else {Cycle(1).SetPosition(.25f);Cycle(2).SetPosition(.5f);}
        Text=request.Text;Storage.Float(0x178,.3f);calls.PrepareFont(this,FontGlobal,Text);
        Storage.Int(0x38,0);Storage.Float(4,request.X);Storage.Float(8,request.Y);Storage.Int(0x58,0);Storage.Int(0x60,0);
        Storage.Int(0x160,0);Storage.Int(0x14,0);Storage.Float(0x17c,1);Storage.Float(0xc,.5625f);
        Storage.Byte(0x18c,0);Storage.Byte(0x18d,0);Storage.Int(0x180,-1);Storage.Int(0x184,-1);Storage.Float(0x190,1);Storage.Int(0x50,3);
    }
    //0xadc68 calls original global Rand0x10cbc8: one31-bit MT draw, signed
    // remainder, integer subtraction, int->float conversion and float division.
    public static float RandomFloat(MTRand global)
    {int draw=unchecked((int)global.Next()),shifted=unchecked(draw%1000000-500000);return (float)shifted/500000f;}
    private void WriteColor(int offset,NativeColor color)
    {Storage.Int(offset,color.R);Storage.Int(offset+4,color.G);Storage.Int(offset+8,color.B);Storage.Int(offset+12,color.A);}
    private static int Word(float value)
    {if(float.IsNaN(value))return 0;if(value>=2147483648f)return int.MaxValue;if(value<=-2147483648f)return int.MinValue;return unchecked((int)value);}
}

public sealed partial class CBoardBej3State
{
    // Real point construction and ColorCycle helpers are bound here; only the
    // owning global RNG/default palette/font service and libm are supplied.
    public CEffectState? AddPoints(BlitzAddPointsRequest request,BlitzPointConstructorCalls constructor,
        Func<double,double,double> pow,bool hasTextFont=true)=>
        AddPoints(request,hasTextFont,r=>BlitzPointData.CreateNative(r,constructor),pow);
}
