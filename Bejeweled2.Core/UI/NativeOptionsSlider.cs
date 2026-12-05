namespace Sexy;

// Target OptionsSlider, separate from the framework's generic slider.
public sealed class NativeOptionsSlider
{
    public double Value; // +0x110
    public bool Dragging; // +0x11c
    public int RelativeX; // +0x120
    public void SetValue(double value) // 0x00012e38
    {Value=value;if(value<0)Value=0;else if(!(value<=1))Value=1;}
    public int KnobPosition(int width,int knobWidth)=>(int)((double)unchecked(width-knobWidth)*Value);
    public void Down(int x,int width,int knobWidth,Action<double> changed) // 0x000135f8
    {
        int position=KnobPosition(width,knobWidth);
        if(position<=x && x<unchecked(position+knobWidth)){RelativeX=unchecked(x-position);Dragging=true;return;}
        Dragging=true;double next=(double)x/(double)width;
        if(Value!=next){SetValue(next);changed(Value);}
    }
    public void Drag(int x,int width,int knobWidth,Action<double> changed) // 0x00013534
    {
        if(!Dragging)return;
        double previous=Value,next=(double)unchecked(x-RelativeX)/(double)unchecked(width-knobWidth);Value=next;
        if(next<0){Value=0;if(previous==0)return;}
        else{if(next>1){next=1;Value=1;}if(next==previous)return;}
        changed(Value);
    }
    public void Up(Action<double> changed){Dragging=false;changed(Value);} // 0x00012e7c, always notifies.
}
