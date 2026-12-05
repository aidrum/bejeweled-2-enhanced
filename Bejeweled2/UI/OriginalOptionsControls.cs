using Microsoft.Xna.Framework;

namespace Sexy;

// Native OptionsSlider Draw 0x00013280 and touch 0x000135f8/0x00013534/0x00012e7c.
public sealed class OriginalOptionsSlider(int id,Action<int,double> changed,bool blitzStyle=false) : OriginalInterfaceControl
{
    public NativeOptionsSlider State {get;}=new();
    public void SetValue(double value){State.SetValue(value);MarkDirty();}
    public override void MouseDown(int x,int y,int clicks){State.Down(x,mWidth,Res.IMAGE_SLIDER_BALL_RING.mWidth,v=>changed(id,v));MarkDirty();}
    public override void MouseDrag(int x,int y){State.Drag(x,mWidth,Res.IMAGE_SLIDER_BALL_RING.mWidth,v=>changed(id,v));MarkDirty();}
    public override void MouseUp(int x,int y,int clicks){State.Up(v=>changed(id,v));MarkDirty();}
    public override void Draw(Graphics g)
    {
        float opacity=Motion.Opacity;if(!(opacity>0))return;
        if(blitzStyle)
        {
            // Subclass Draw0x000ffcc0. Touch retains the base ring-width arithmetic.
            Image knob=Res.IMAGE_BLITZ_SLIDER,bar=Res.IMAGE_BLITZ_SLIDER_BAR;
            g.SetColorizeImages(opacity<1);g.SetColor(new Color(255,255,255,(int)(opacity*255f)));
            g.DrawImage(bar,16,(knob.mHeight>>1)-8);
            g.DrawImage(knob,(int)(State.Value*(bar.mWidth-(knob.mWidth>>1)))+11,0);return;
        }
        Image ring=Res.IMAGE_SLIDER_BALL_RING,track=Res.IMAGE_SLIDER_RING;
        int y=unchecked(ring.mHeight-track.mHeight)/2,position=State.KnobPosition(mWidth,ring.mWidth);
        bool pressed=mIsDown && mIsOver && !mDisabled,colorized=opacity<1;
        g.SetColorizeImages(colorized);g.SetColor(new Color(255,255,255,(int)(opacity*255f)));
        Image fill=Res.IMAGE_SLIDER_FILL;
        g.DrawImage(fill,new TRect(16,unchecked(y+3),position,fill.mHeight),new TRect(0,0,fill.mWidth,fill.mHeight));
        g.SetColorizeImages(colorized || !pressed);g.SetColor(new Color(255,255,255,(int)(opacity*127f)));
        g.DrawImageBox(new TRect(12,y,unchecked(mWidth-24),track.mHeight),track);g.DrawImage(ring,position,0);
        g.SetColorizeImages(colorized);g.SetColor(new Color(255,255,255,(int)(opacity*255f)));g.DrawImage(Res.IMAGE_SLIDER_BALL,unchecked(position+11),11);
    }
}

// OptionsCheckbox 0x00012efc toggles on touch-down; 0x00013c10 draws the ring
// and centered checked/unchecked icon at original opacity/pressed brightness.
public sealed class OriginalOptionsCheckbox(int id,Action<int,bool> changed,bool blitzStyle=false) : OriginalInterfaceControl
{
    public bool Checked;
    // Compact ordinary landscape settings accommodate the port's extra row.
    public float ImageScale=1f;
    public override void MouseDown(int x,int y,int clicks){Checked=!Checked;changed(id,Checked);MarkDirty();}
    public override void Draw(Graphics g)
    {
        float opacity=Motion.Opacity;if(!(opacity>0))return;
        if(blitzStyle)
        {
            // Subclass Draw0x000ffeb0, including the signed centered checkmark.
            Image box=Res.IMAGE_BLITZ_CHECK_BOX,check=Res.IMAGE_BLITZ_CHECK_MARK;
            bool down=mIsDown && mIsOver && !mDisabled;
            g.SetColorizeImages(opacity<1 || !down);g.SetColor(new Color(255,255,255,(int)(opacity*127f)));g.DrawImage(box,0,0);
            g.SetColorizeImages(opacity<1);g.SetColor(new Color(255,255,255,(int)(opacity*255f)));
            if(Checked)g.DrawImage(check,(box.mWidth-check.mWidth)/2,(box.mHeight-check.mHeight)/2);return;
        }
        Image ring=Res.IMAGE_SLIDER_BALL_RING,image=Checked?Res.IMAGE_CHECKBOX_CHECKED:Res.IMAGE_CHECKBOX_UNCHECKED;
        bool pressed=mIsDown && mIsOver && !mDisabled,colorized=opacity<1;
        g.SetColorizeImages(colorized || !pressed);g.SetColor(new Color(255,255,255,(int)(opacity*127f)));DrawImage(ring,0,0);
        g.SetColorizeImages(colorized);g.SetColor(new Color(255,255,255,(int)(opacity*255f)));DrawImage(image,unchecked(ring.mWidth-image.mWidth)/2,unchecked(ring.mHeight-image.mHeight)/2);
        void DrawImage(Image source,int x,int y)
        {
            if(ImageScale==1f)g.DrawImage(source,x,y);
            else
            {
                // Scale around one shared floating-point center. Truncating
                // each sprite's position/size separately shifts the smaller
                // check circle relative to its ring at compact UI sizes.
                var matrix=new SexyMatrix3();matrix.m00=matrix.m11=ImageScale;matrix.m22=1;
                g.DrawImageMatrix(source,matrix,ring.mWidth*ImageScale*.5f,ring.mHeight*ImageScale*.5f);
            }
        }
    }
}
