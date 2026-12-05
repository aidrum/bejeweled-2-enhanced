namespace Sexy;

// Widget geometry services preserve the original virtual Resize(TRect) calls.
public sealed class NativeUiWidget(Func<NativeSourceRect> read,Action<NativeSourceRect> resize,Action<int,int>? move=null)
{
    public NativeSourceRect Rect=>read();
    public void Resize(NativeSourceRect rect)=>resize(rect);
    public void Move(int x,int y){if(move is not null)move(x,y);else resize(Rect with{X=x,Y=y});}
}
public static class NativeUiLayout
{
    // Complete 0x00045f8c and 0x00045fc8. Rect is shared mutable layout state.
    public static void Below(NativeUiWidget widget,ref NativeSourceRect rect)
    {
        rect=rect with{Height=widget.Rect.Height};widget.Resize(rect);
        rect=rect with{Y=unchecked(rect.Y+rect.Height),Height=0};
    }
    public static void Above(NativeUiWidget widget,ref NativeSourceRect rect)
    {
        int height=widget.Rect.Height;rect=rect with{Y=unchecked(rect.Y-height),Height=height};
        widget.Resize(rect);rect=rect with{Height=0};
    }
    // Complete 0x00046368, row with fixed label width and remaining control.
    public static void Row(NativeUiWidget label,int labelWidth,NativeUiWidget control,ref NativeSourceRect rect)
    {
        int height=Math.Max(label.Rect.Height,control.Rect.Height);rect=rect with{Height=height};
        label.Resize(new(rect.X,unchecked(rect.Y+unchecked(height-label.Rect.Height)/2),labelWidth,label.Rect.Height));
        control.Resize(new(unchecked(rect.X+labelWidth),unchecked(rect.Y+unchecked(rect.Height-control.Rect.Height)/2),unchecked(rect.Width-labelWidth),control.Rect.Height));
        rect=rect with{Y=unchecked(rect.Y+rect.Height),Height=0};
    }
    // Complete 0x00046448. Both columns get the larger height and width/2.
    public static void PairAbove(NativeUiWidget left,NativeUiWidget right,ref NativeSourceRect rect)
    {
        int height=Math.Max(left.Rect.Height,right.Rect.Height);rect=rect with{Y=unchecked(rect.Y-height),Height=height};
        var frame=new NativeSourceRect(rect.X,rect.Y,rect.Width/2,height);left.Resize(frame);
        right.Resize(frame with{X=unchecked(frame.X+frame.Width)});rect=rect with{Height=0};
    }
}
