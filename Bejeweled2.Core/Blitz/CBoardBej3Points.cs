using System.Globalization;

namespace Sexy;

public sealed partial class BlitzPointData(CEffectState storage)
{
    public CEffectState Storage {get;}=storage;
    public string Text="";
    public uint FontGlobal;
    // Native image pointers+0x3c..+0x4c; resource ownership stays separate
    // from scalar storage. Only the first three are destroyed by this target.
    public object?[] Images {get;}=new object?[5];
    // Five native ColorCycle objects at+0x6c, stride0x30. Their color
    // vectors are managed ownership; all scalar fields remain in Storage.
    public List<NativeColor>[] CycleColors {get;}=[[],[],[],[],[]];
    public NativeColorCycle Cycle(int index)=>new(Storage.Slice(0x6c+index*0x30,0x30),CycleColors[index]);
}
public sealed record BlitzPointConstruction(uint FontGlobal,string Text,int X,int Y,float Timer,int Justification,NativeColor Color,int Animation);
public sealed record BlitzAddPointsCalls(bool HasTextFont,Func<BlitzPointConstruction,BlitzPointData> CreatePoint,
    Action<BlitzPointData,int,float> SetCyclePosition,Func<double,double,double> Pow);

public sealed partial class CBoardBej3State
{
    // Native lazy cycle palette0x33ce58, initialized by0x932a4. No later Live
    // palette/data is substituted; its native initializer runs in caller captures.
    private static readonly NativeColor[] PointCycleColors=[new(255,0,0),new(255,255,0),new(0,255,0),
        new(0,255,255),new(0,0,255),new(255,0,255)];

    public CEffectState? AddPoints(BlitzAddPointsRequest request,bool hasTextFont,
        Func<BlitzPointConstruction,BlitzPointData> createPoint,Func<double,double,double> pow)=>
        AddPoints(request,new(hasTextFont,createPoint,(point,index,position)=>point.Cycle(index).SetPosition(position),pow));

    // Complete AddPoints0x932a4. Point construction and ColorCycle::SetPosition
    // are explicit presentation dependencies. Native libm pow is a platform
    // service; float/double boundaries, stat widths and operation order remain
    // here. PointsManager vector growth and string ownership adapt to CLR.
    public CEffectState? AddPoints(BlitzAddPointsRequest request,BlitzAddPointsCalls calls)
    {
        int original=request.Points;if(original<=0)return null;
        float multiplier=request.UsePointMultiplier==0?1f:(float)Int(0xd94)*5f;
        int points=SignedFloatWord((float)original*multiplier);BlitzPointData? point=null;
        if(request.X>=0 && request.Y>=0)
        {
            int corrected=SignedDoubleWord((double)original*calls.Pow(Int(0xd94),.44999998807907104));
            int scalePoints=original,displayValue=points;
            if(request.MatchId!=-1)
                foreach(var raw in PointsManager.Points)if(raw.Int(0x180)==request.MatchId)
                {
                    point=PointsManager.Data(raw);raw.Int(0x14,0);raw.Float(0x17c,1f);
                    float dest=raw.Float(0x5c)+.05f;raw.Int(0x188,unchecked(points+raw.Int(0x188)));
                    raw.Float(0x5c,dest<1f?dest:1f);raw.Float(0x2c,1f);
                    corrected=unchecked(corrected+raw.Int(0x1c));scalePoints=unchecked(original+raw.Int(0x18));displayValue=raw.Int(0x188);break;
                }
            string text=displayValue.ToString(CultureInfo.InvariantCulture);
            float progress=Unit((float)scalePoints),correctedProgress=Unit((float)corrected);
            float doubled=progress+progress;float destBlend=doubled<1f?doubled:1f;
            int y=request.Y<120?120:request.Y;
            if(point is null)
            {
                if(calls.HasTextFont)
                {
                    point=calls.CreatePoint(new(0x2f6308u,text,request.X,y,1f,0,request.Color,-1));
                    var raw=point.Storage;raw.Int(0x184,request.MoveCreditId);raw.Int(0x180,request.MatchId);
                    float delta=1f-.6f;raw.Float(0x5c,destBlend*delta+.6f);
                    raw.Int(0x68,0x3e19999a);double dampProduct=(double)scalePoints*.0015;float damp=(float)(.46+dampProduct);
                    raw.Float(0x64,damp);if(damp>.962f)raw.Float(0x64,.962f);
                    raw.Int(0x188,points);PointsManager.Add(point);
                }
            }
            else
            {
                point.Text=text;var raw=point.Storage;raw.Float(0x178,.3f); // RestartWobble0xabf44.
                if(raw.Byte(0x18c)==0){raw.Float(4,((float)request.X+raw.Float(4))*.5f);raw.Float(8,((float)y+raw.Float(8))*.5f);}
            }
            // Native requires loaded font resources: if creation was skipped
            // with no existing point, its following dereference is invalid.
            var p=point!.Storage;var color=request.Color;
            p.Int(0x164,color.R);p.Int(0x168,color.G);p.Int(0x16c,color.B);p.Int(0x170,color.A);
            point.CycleColors[0].Clear();point.CycleColors[1].Clear(); // Cycle2 deliberately retains old entries.
            float cycleInput=(correctedProgress-.3f)*2f;
            float aboveHalf=correctedProgress-.5f,alphaInput=aboveHalf*3f;
            for(int i=0;i<6;i++)
            {
                float mix=cycleInput<=0f?0f:cycleInput;if(1f<=mix)mix=1f;
                float above=aboveHalf>0f?aboveHalf:0f;
                float brightness=(i&1)==0?.5f:above+.5f;
                point.CycleColors[0].Add(Blend(PointCycleColors[i],color,mix,brightness,255));
                float secondInput=correctedProgress-.1f,secondAbove=secondInput<=0f?0f:secondInput;
                float secondBrightness=(i&1)==0?.5f:secondAbove+.5f;
                float alpha=alphaInput>0f?alphaInput:0f;
                point.CycleColors[1].Add(Blend(PointCycleColors[i],color,mix,secondBrightness,SignedFloatWord(alpha*255f)));
                float thirdInput=correctedProgress-1f,third=thirdInput<=0f?0f:thirdInput;if(!(third<1f))third=1f;
                point.CycleColors[2].Add(Blend(PointCycleColors[i],color,third,1f,178));
            }
            calls.SetCyclePosition(point,0,.25f);calls.SetCyclePosition(point,1,.75f);
            p.Byte(0x15c,1);p.Int(0x1c,corrected);p.Int(0x18,scalePoints);p.Float(0x178,progress*.7f);
            float opacity=correctedProgress*0f+.75f;float limited=opacity<1f?opacity:1f;
            p.Int(0x170,SignedFloatWord(limited*255f));p.Float(0x2c,progress*1.6f+.6f);p.Float(0x58,p.Float(0x5c)*.1f);
        }
        int remaining=SignedFloatWord((float)points/5f);
        while(remaining>0)
        {
            int batch=remaining>10?10:remaining,old=0;
            foreach(var move in MoveData)if(move.Int(0x14)==request.MoveCreditId){old=SignedFloatWord((float)move.Int(0x38)/5f);break;}
            double next=calls.Pow(unchecked(old+batch),.8),previous=calls.Pow(old,.8);
            if(request.AddToTube!=0)Int(0xd8c,unchecked(Int(0xd8c)+SignedDoubleWord((next-previous)*3d)));
            remaining=unchecked(remaining-batch);int value=SignedFloatWord((float)batch*5f);Int(0xd40,unchecked(Int(0xd40)+value));
            if(request.MoveCreditId!=-1)foreach(var move in MoveData)if(move.Int(0x14)==request.MoveCreditId)
            {
                uint low=unchecked((uint)move.Int(0x38)),add=unchecked((uint)value),sum=unchecked(low+add);
                move.Int(0x38,unchecked((int)sum));move.Int(0x3c,unchecked(move.Int(0x3c)+(value>>31)+(sum<low?1:0)));
            }
        }
        Score=unchecked(Score+points);return point?.Storage;
    }
    private static float Unit(float value){float v=(value-50f)/1000f;float upper=v<1f?v:1f;return upper>0f?upper:0f;}
    private static NativeColor Blend(NativeColor cycle,NativeColor color,float mix,float brightness,int alpha)
    {
        float inverse=1f-mix;
        int Channel(int original,int rotating){float baseColor=brightness*(float)original;float partial=baseColor*inverse;float cap=partial<255f?partial:255f;float changing=(float)rotating*mix;return SignedFloatWord(changing+cap);}
        return new(Channel(color.R,cycle.R),Channel(color.G,cycle.G),Channel(color.B,cycle.B),alpha);
    }
}
