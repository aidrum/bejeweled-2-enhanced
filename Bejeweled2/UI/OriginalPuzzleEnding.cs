using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// PC x86 EffectOverlay Draw0x5b59b2, ending region0x5b654c..0x5b6c71.
// Geometry/timeline are original PC data/code. Native mobile fonts replace
// PC font resources; only artwork lives in the dedicated PuzzleEnding atlas.
public sealed class OriginalPuzzleEnding:IDisposable
{
    private readonly Bejeweled2App app;
    private readonly Image atlas;
    private readonly Dictionary<string,TRect> regions=[];
    private readonly ImageFont creditsFont;
    private readonly ActiveFontLayer creditsLayer;
    private readonly int creditsHeadingWidth;
    private readonly NativePoint[] renderPoints;
    private readonly TriVertex[,] triangles=new TriVertex[2500,3];
    private float scale,x,y,u,v;
    private int triangleCount;
    public PcPuzzleEnding State {get;}
    public OriginalPuzzleEnding(Bejeweled2App app,int tick)
    {
        this.app=app;
        atlas=app.GetImage("puzzles/ending/PuzzleEnding",true)??throw new IOException("Missing dedicated PuzzleEnding spritesheet.");
        using var json=JsonDocument.Parse(ContentFS.ReadAllBytes("puzzles/ending/PuzzleEnding.json"));
        foreach(var item in json.RootElement.EnumerateObject()){var a=item.Value;regions.Add(item.Name,new(a[0].GetInt32(),a[1].GetInt32(),a[2].GetInt32(),a[3].GetInt32()));}
        State=new(PcPuzzleEndingData.Read(ContentFS.ReadAllBytes("puzzles/ending/EndingData.json")),NativeRandomSources.Process.Global.Next,tick);
        renderPoints=new NativePoint[State.Points.Length];
        creditsFont=new((ImageFont)Res.FONT_TINY_TEXT);creditsLayer=creditsFont.mActiveLayerList.Single();
        creditsHeadingWidth=Math.Max(1,creditsFont.StringWidth(State.Data.Credits[0]));
    }
    public void Update()
    {State.Update();foreach(string sound in State.SoundEvents)app.PlaySample(Res.Sound(sound));State.SoundEvents.Clear();}
    public void Draw(Graphics g)
    {
        var safe=app.Viewport.SafeBounds;
        // Preserve the original face proportions in either orientation.
        // Extra-tall phones fit its complete400px-wide silhouette safely.
        scale=Math.Min(safe.mHeight/768f,(safe.mWidth-16)/400f);
        x=safe.mX+(safe.mWidth-1024*scale)*.5f;y=safe.mY+(safe.mHeight-768*scale)*.5f;
        // The PC's outer38/728 rows ended behind its letterbox strips.
        // Extend those rows to the current full display (including cutouts),
        // sharing the adapted points between lines and translucent polygons.
        // Interior face/morph coordinates and native state stay unchanged.
        var display=app.Viewport.ClipBounds;
        int top=(int)Math.Floor((display.mY-y)/scale)-1,
            bottom=(int)Math.Ceiling((display.mY+display.mHeight-y)/scale)+1;
        for(int i=0;i<renderPoints.Length;i++)
        {
            var point=State.Points[i];int edge=State.Data.Poses[3][i].Y;
            renderPoints[i]=new(point.X,edge==38?top:edge==728?bottom:point.Y);
        }
        var solid=regions["solid"];u=(solid.mX+.5f)/atlas.mWidth;v=(solid.mY+.5f)/atlas.mHeight;
        triangleCount=0;
        if(State.Phase>5&&State.FaceAlpha>0)
        {
            foreach(var poly in State.Data.Polygons)
            {
                int[] alpha=[13,26,64,90,128,13,26,64,90,128];
                int rgb=poly.Color<5?255:0;
                Color color=new(rgb,rgb,rgb,(int)(alpha[poly.Color]*State.FaceAlpha));Graphics.PremultiplyColour(ref color);
                Polygon(poly.Vertices,color);
            }
            Flush(g,false);
        }
        if(State.LineReveal>0&&State.FaceAlpha>0)
        {
            Color color=new(128,128,128,(int)(State.FaceAlpha*255));Graphics.PremultiplyColour(ref color);
            foreach(var line in State.Data.Lines)
            {
                var a=renderPoints[line.X];var b=renderPoints[line.Y];
                // Original line grows from its first endpoint at+0x170.
                float bx=(int)(a.X+(b.X-a.X)*(double)State.LineReveal),by=(int)(a.Y+(b.Y-a.Y)*(double)State.LineReveal);
                float dx=bx-a.X,dy=by-a.Y,length=MathF.Sqrt(dx*dx+dy*dy);if(length==0)continue;
                float nx=-dy/length*.5f,ny=dx/length*.5f;
                Triangle(a.X+nx,a.Y+ny,bx+nx,by+ny,a.X-nx,a.Y-ny,color);
                Triangle(bx+nx,by+ny,bx-nx,by-ny,a.X-nx,a.Y-ny,color);
            }
            Flush(g,true);
        }
        if(State.Phase is 6 or 7)Hypercube(g,84);
        else if(State.Phase==8)
        {
            // Native even-sized destination, centered after separate _ftol.
            int size=(int)((float)((1d-State.Travel)*84d))&~1;
            if(size>0)Hypercube(g,size);
        }
        foreach(var gem in State.Gems)Sprite(g,"gem"+gem.Color,(int)gem.X,(int)gem.Y,1);
        g.SetDrawMode(0);g.SetColor(new Color(255,255,255,(int)(State.WhiteFlash*255)));
        if(State.WhiteFlash>0)g.FillRect(app.Viewport.ClipBounds);
        int sparkle=(State.Time-2000)/5;
        if(State.Time>=2000&&sparkle<14)Sprite(g,"sparkle"+sparkle.ToString("D2"),519,404,1,true);
        DrawCredits(g,safe);
        // Requested mobile presentation: retain the native phase timing but
        // leave the full backdrop visible instead of drawing letterbox strips.
        if(State.CompletionAlpha>0)
        {
            const string title="GALAXY COMPLETED";float fit=Math.Min(1,(safe.mWidth-20f)/Res.FONT_HUGE.StringWidth(title));
            OriginalGalaxyMap.Text(g,title,safe.mX+safe.mWidth*.5f,y+200*scale,fit,true,Res.FONT_HUGE,new Color(255,255,255,State.CompletionAlpha));
        }
    }
    private void DrawCredits(Graphics g,TRect safe)
    {
        if(State.CreditsY>=768)return;
        creditsLayer.mSolidColor=new Color(0,0,0,(int)(State.CreditsAlpha*255));
        // Enlarge font, row spacing and travel together. Each authored row
        // still enters at its original time, without extending the ending.
        const float enlargement=1.5f;
        bool landscape=app.IsLandscape();
        float columnWidth=landscape?Math.Min(480,safe.mWidth):safe.mWidth;
        float left=safe.mX+(safe.mWidth-columnWidth)*.5f+12;
        // Landscape uses a fixed3:2 column, even on wider displays.
        // Portrait retains its existing font, spacing and scroll transform.
        float fontScale=landscape?(columnWidth-24)*.8f/creditsHeadingWidth:scale*24/creditsFont.GetHeight();
        float creditScale=landscape?fontScale*creditsFont.GetHeight()/24:scale;
        int wrap=(int)((columnWidth-24)/fontScale);
        for(int i=0;i<State.Data.Credits.Length;i++)
        {
            float baseline=safe.mY+safe.mHeight+(State.CreditsY-768+i*24)*creditScale*enlargement;
            if(baseline<safe.mY-100*fontScale||baseline>safe.mY+safe.mHeight+50*fontScale)continue;
            string text=State.Data.Credits[i];if(text.Length==0)continue;
            var lines=NativePlainText.Compose(text,wrap,creditsFont.StringWidth,creditsFont.CharWidthKern,creditsFont.GetAscent(),creditsFont.GetLineSpacing());
            foreach(var line in lines.Lines)
                OriginalGalaxyMap.Text(g,line.Text,left+(line.X+creditsFont.StringWidth(line.Text)*.5f)*fontScale,
                    baseline+(line.Baseline-creditsFont.GetAscent())*fontScale,fontScale,true,creditsFont);
        }
    }
    private void Hypercube(Graphics g,int size)
    {
        // The ending always uses the mobile sprite, regardless of PC Hypercube.
        // Reuse the mobile board's20-frame40px resource and native cadence
        // (ARM gem draw0x74808); retain the PC ending's84px size/spiral.
        var image=Res.IMAGE_WILDCARD_DESTROYER;
        var m=new SexyMatrix3();m.m00=m.m11=scale*size/40f;m.m22=1;
        g.SetColorizeImages(true);g.SetColor(Color.White);g.SetDrawMode(0);
        g.DrawImageMatrix(image,m,image.GetCelRect(State.Tick/6%20),x+(int)State.GemX*scale,y+(int)State.GemY*scale);
    }
    private void Sprite(Graphics g,string name,float cx,float cy,float size,bool additive=false)
    {
        var m=new SexyMatrix3();m.m00=m.m11=scale*size;m.m22=1;
        var previousMode=g.GetDrawMode();
        g.SetColorizeImages(true);g.SetColor(Color.White);g.SetDrawMode(additive?1:0);
        g.DrawImageMatrix(atlas,m,regions[name],x+cx*scale,y+cy*scale);
        // The70-tick credits sparkle must not leave the following mobile
        // menu control using its additive blend mode.
        g.SetDrawMode(previousMode);
    }
    private void Polygon(int[] vertices,Color color)
    {
        // Native FillPoly accepts concave polygons. Ear clipping is a GPU
        // drawing adapter over the original ordered vertices, not face logic.
        var left=vertices.ToList();long area=0;
        for(int i=0;i<left.Count;i++){var a=renderPoints[left[i]];var b=renderPoints[left[(i+1)%left.Count]];area+=(long)a.X*b.Y-(long)a.Y*b.X;}
        int sign=area<0?-1:1,guard=left.Count*left.Count;
        while(left.Count>2&&guard-->0)
        {
            bool removed=false;
            for(int i=0;i<left.Count;i++)
            {
                var a=renderPoints[left[(i+left.Count-1)%left.Count]];var b=renderPoints[left[i]];var c=renderPoints[left[(i+1)%left.Count]];
                long cross=Cross(a,b,c)*sign;
                if(cross<0)continue;
                if(cross==0){left.RemoveAt(i);removed=true;break;}
                bool contains=false;
                for(int j=0;j<left.Count;j++)
                {
                    if(j==i||j==(i+1)%left.Count||j==(i+left.Count-1)%left.Count)continue;
                    var p=renderPoints[left[j]];
                    if(Cross(a,b,p)*sign>0&&Cross(b,c,p)*sign>0&&Cross(c,a,p)*sign>0){contains=true;break;}
                }
                if(contains)continue;
                Triangle(a.X,a.Y,b.X,b.Y,c.X,c.Y,color);left.RemoveAt(i);removed=true;break;
            }
            if(!removed)break; // Degenerate/intersecting edges during a pose change.
        }
        static long Cross(NativePoint a,NativePoint b,NativePoint c)=>(long)(b.X-a.X)*(c.Y-a.Y)-(long)(b.Y-a.Y)*(c.X-a.X);
    }
    private void Triangle(float ax,float ay,float bx,float by,float cx,float cy,Color color)
    {
        triangles[triangleCount,0]=Vertex(ax,ay);triangles[triangleCount,1]=Vertex(bx,by);triangles[triangleCount++,2]=Vertex(cx,cy);
        TriVertex Vertex(float px,float py){var result=new TriVertex(x+px*scale,y+py*scale,u,v);result.color=color;return result;}
    }
    private void Flush(Graphics g,bool additive)
    {if(triangleCount>0)g.DrawTrianglesTex(atlas,triangles,triangleCount,null,additive?Graphics.DrawMode.DRAWMODE_ADDITIVE:Graphics.DrawMode.DRAWMODE_NORMAL);triangleCount=0;}
    public void Dispose(){creditsFont.Dispose();atlas.Dispose();}
}
