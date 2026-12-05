using System.Globalization;

namespace Sexy;

public sealed record NativeScoresDrawCalls(Action<bool> Colorize,Action<int,int,int,int> Color,
    Action<NativeSourceRect> Background,Action<bool> Font,Func<int> Ascent,Func<int> Height,
    Func<string,int> Width,Action<string,int,int> Text,Action<NativeSourceRect> Fill,Action<bool> Additive,
    Action<string,int,int,NativeSourceRect> ClippedText,Action<string,int> CenteredText);

public sealed class NativeScoresWidget
{
    public int Category; // +0x110; 2 = Rank, 0 = Classic, 1 = Action
    public string Rank=""; // +0x114
    public NativeSourceRect Tabs,TextFrame; // +0x118 / +0x128
    public static readonly string[] Prefixes=["New","Junior","Apprentice","Journeyman","Senior","Expert","Pro","Master","Superior","Legendary"];
    public static readonly string[] Suffixes=["Gemwasher","Appraiser","Digger","Searcher","Collector","Geologist","Gemologist","Jeweler","Polisher","Bezelier","Etcher","Engraver","Gemcarver","Lapidary","Glyptographer","Jewelcrafter"];
    // Constructor 0x000d3510: Setup does not reselect the category.
    public NativeScoresWidget(int lastMode)=>Category=unchecked((uint)lastMode)>2?2:lastMode;
    // Complete 0x000d3348. Original pointer tables 0x2e5728 / 0x2e5750.
    public void Setup(NativePlayerStatistics p)
    {
        int prefix=0;int[] cutoffs=[500,1000,2500,5000,10000,25000,50000,100000,250000];
        foreach(int cutoff in cutoffs)if(p.TotalClearedGems>=cutoff)prefix++;
        int suffix=p.DefaultPuzzlesSolved>=80?5:p.DefaultPuzzlesSolved>=70?4:p.DefaultPuzzlesSolved>=40?3:p.DefaultPuzzlesSolved>=20?2:p.DefaultPuzzlesSolved>0?1:0;
        int level=p.HighestLevels[3];suffix+=level>=100?3:level>=50?2:level>=10?1:0;
        level=p.HighestLevels[0];suffix+=level>=20?3:level>=10?2:level>=5?1:0;
        level=p.HighestLevels[1];suffix+=level>=12?4:level>=9?3:level>=6?2:level>=3?1:0;
        Rank=Prefixes[prefix]+" "+Suffixes[suffix];
    }
    // Complete 0x000d3218; actual insets initialized by 0x0000a43c.
    public void Layout(int width,int height)
    {Tabs=new(17,16,unchecked(width-34),40);TextFrame=new(28,64,unchecked(width-56),unchecked(height-86));}
    // Complete 0x000d32a8. Touch location is converted from float to signed int.
    public void TouchEnded(float x,float y,int width,Action click)
    {if((int)y>=56)return;click();int column=(int)x/(width/3);Category=column==0?2:column==1?0:1;}
    // Complete 0x000d3590, preserving float alpha and original integer centers.
    public void DrawBar(int width,int height,bool landscape,float opacity,NativeScoresDrawCalls c)
    {
        int alpha=(int)(opacity*255f);c.Colorize(true);c.Color(255,255,255,alpha);c.Background(new(0,0,width,height));c.Font(false);
        int column=unchecked(Tabs.Width+2)/3,ascent=c.Ascent(),baseline=unchecked(Tabs.Y+18+ascent/2);
        c.Color(0,255,0,(int)(opacity*50f));c.Fill(Tabs);c.Color(0,0,0,(int)(opacity*60f));
        c.Fill(new(unchecked(Tabs.X+column),Tabs.Y,1,40));c.Fill(new(unchecked(Tabs.X+column*2),Tabs.Y,1,40));
        Label("RANK",2,unchecked(Tabs.X+column/2));Label("CLASSIC",0,unchecked(Tabs.X+Tabs.Width/2));Label("ACTION",1,unchecked(Tabs.X+column*2+column/2));
        c.Additive(true);c.Color(255,255,0,(int)(opacity*80f));
        int x=0,w=unchecked(column-1);
        if(Category==1){x=unchecked(Tabs.X+1+column*2);w=unchecked(w-(landscape?1:2));}
        else if(Category==2){x=Tabs.X;w=column;}
        else if(Category==0)x=unchecked(Tabs.X+1+column);
        c.Fill(new(x,Tabs.Y,w,40));c.Additive(false);c.Color(255,255,255,(int)(opacity*40f));c.Fill(new(Tabs.X,Tabs.Y,Tabs.Width,20));
        void Label(string text,int category,int center)
        {int channel=Category==category?255:127;c.Color(channel,channel,channel,alpha);int measured=c.Width(text);c.Text(text,unchecked(center-measured/2),baseline);}
    }
    // Complete portrait 0x000d4d18 / landscape 0x000d3e88, ownership and
    // graphics/font/formatting services adapted. Dispatch is 0x000d65b0.
    public void Draw(int width,int height,bool landscape,float opacity,NativePlayerStatistics p,NativeScoresDrawCalls c)
    {
        DrawBar(width,height,landscape,opacity,c);int alpha=(int)(opacity*255f);
        c.Font(false);c.Color(255,255,255,alpha);int line=c.Height();
        if(Category==2)
        {
            string time=(p.TotalSeconds/3600).ToString(CultureInfo.InvariantCulture)+"h "+(p.TotalSeconds/60%60).ToString(CultureInfo.InvariantCulture)+"m";
            if(landscape)
            {
                c.Text("Rank: "+Rank,30,90);c.Text("Best Score: "+Number(p.BestScore),30,unchecked(90+line));
                c.Text("Gems Collected: "+Number(p.TotalClearedGems),30,unchecked(90+line*2));c.Text("Biggest Cascade: x"+p.BestCascadeLines.ToString(CultureInfo.InvariantCulture),30,unchecked(90+line*3));
                c.Text("Time Played: "+time,240,90);c.Text("Biggest Combo: "+Number(p.BestCascadeScore),240,unchecked(90+line));
                c.Text("Power Gems Created: "+Number(p.TotalPowerGems),240,unchecked(90+line*2));c.Text("Hyper Cubes Created: "+Number(p.TotalHypercubes),240,unchecked(90+line*3));
            }
            else
            {
                string[] labels=["Rank: ","Best Score:","Gems Collected:","Biggest Cascade:","Biggest Combo:","Power Gems Created:","Hyper Cubes Created:","Time Played:"];
                string[] values=[Rank,Number(p.BestScore),Number(p.TotalClearedGems),"x"+Number(p.BestCascadeLines),Number(p.BestCascadeScore),Number(p.TotalPowerGems),Number(p.TotalHypercubes),time];
                int y=90;for(int i=0;i<8;i++){c.Text(labels[i],30,y);Right(values[i],unchecked(width-30),y);y=unchecked(y+line+(i==0?4:0));}
            }
            return;
        }
        int mode=Category==0?0:1,count=0;while(count<5 && p.HighScores[mode,count].Score>0)count++;
        if(count==0){c.Font(true);c.CenteredText("NO HIGH SCORES",unchecked(height/2-line/2));return;}
        int nameX=landscape?51:45,scoreX=landscape?375:260,levelX=landscape?449:298,headingY=landscape?90:110;
        c.Text("Name",nameX,headingY);Right("Score",scoreX,headingY);Right(landscape?"Level":"Lvl",levelX,headingY);
        int rowY=unchecked(headingY+line);
        for(int i=0;i<count;i++)
        {
            if(p.LastHighScorePositions[mode]==i)c.Color(0,255,0,alpha);
            var entry=p.HighScores[mode,i];Right((i+1).ToString(CultureInfo.InvariantCulture)+".",landscape?45:35,rowY);
            if(landscape)c.Text(entry.Name,nameX,rowY);else c.ClippedText(entry.Name,nameX,rowY,new(45,0,120,height));
            Right(Number(entry.Score),scoreX,rowY);Right(Number(entry.Level),levelX,rowY);c.Color(255,255,255,alpha);rowY=unchecked(rowY+line);
        }
        void Right(string text,int edge,int y){int measured=c.Width(text);c.Text(text,unchecked(edge-measured),y);}
        static string Number(int value)=>value.ToString("N0",CultureInfo.InvariantCulture);
    }
}
