namespace Sexy;

public sealed record NativeBlitzConnectionBarCalls(Func<int,NativeSourceRect> Child,
    Action<int,int,int> Move,Action<string> Text,Action<int,bool,bool> Button,
    Action<bool,bool> Spinner,Func<bool> SessionValid,Func<bool> Offline);

// ConnectionStatusBarWidget ctor0xec9bc, Setup0xec5f8, SetState0xecdcc.
// SDK session validity remains a platform boundary, distinct from state0.
public static class NativeBlitzConnectionBar
{
    public static void Layout(int width,int state,bool animate,NativeBlitzConnectionBarCalls c)
    {
        var refresh=c.Child(0x120);var login=c.Child(0x124);var spinner=c.Child(0x128);
        c.Move(0x120,unchecked(width-refresh.Width),-1);
        c.Move(0x124,unchecked(width-refresh.Width-login.Width-(login.Width>>3)),-1);
        c.Move(0x128,unchecked(width-spinner.Width),2);SetState(width,state,animate,c);
    }
    public static void SetState(int width,int state,bool animate,NativeBlitzConnectionBarCalls c)
    {
        switch(state)
        {
            case 0:
                c.Spinner(false,animate);
                if(!c.SessionValid())c.Text("Not connected to Facebook");
                else if(!c.Offline()){c.Text("Offline");ConnectedButtons();return;}
                else c.Text("Offline");
                c.Button(0x120,false,animate);c.Button(0x124,true,animate);
                c.Move(0x124,unchecked(width-c.Child(0x120).Width),-1);return;
            case 1:
                c.Text("Connecting...");c.Button(0x120,false,animate);c.Button(0x124,false,animate);c.Spinner(true,animate);return;
            case 2:c.Text("Connection error");break;
            case 3:c.Text("Network unavailable");break;
            case 4:c.Text("Connected");break;
            default:return;
        }
        ConnectedButtons();c.Spinner(false,animate);
        void ConnectedButtons()
        {
            c.Button(0x120,true,animate);var login=c.Child(0x124);
            c.Move(0x124,unchecked(width-c.Child(0x120).Width-login.Width-(login.Width>>3)),-1);
            c.Button(0x124,true,animate);
        }
    }
    // Complete own Draw0xec6e4. Opaque draw deliberately retains inherited tint.
    public static void Draw(float opacity,BlitzBoardDrawCalls c)
    {
        if(!(opacity>0))return;int alpha=unchecked((int)(opacity*255f));
        if(alpha<255){c.Color(new(255,255,255,alpha));c.Colorize(true);}c.Image(0x2f6070,0,0);
    }
}

// PodImageButton58a5c's own visibility/alpha behavior0x55dc0/0x55e10/0x55fc8.
// Fade increment is the original process-global float, supplied by its host.
public sealed class NativeBitmapButtonVisibility
{
    public bool Wanted=true;
    public void Set(bool show,bool animate,Action<bool> disabled,Action<bool> visible,Action<float> alpha)
    {
        Wanted=show;disabled(!show);if(animate)return;visible(show);if(show)alpha(1);
    }
    public void Update(bool visible,float opacity,float increment,Action<bool> visibility,Action<float> alpha)
    {
        if(!Wanted)
        {if(!visible)return;if(opacity<=0)visibility(false);else alpha(Math.Max(opacity-increment,0));}
        else
        {
            if(!visible){alpha(0);visibility(true);opacity=0;}
            if(opacity<1)alpha(Math.Min(opacity+increment,1));
        }
    }
}

// ThrobberWidget0xf12c8 own SetOn/SetOff0xf0ff8/0xf1054, Update0xf1138.
public sealed class NativeBlitzSpinner
{
    public int Frame;
    public void Set(bool show,bool animate,bool visible,Action<bool> visibility,Action<bool> disabled,Action<float> alpha)
    {
        if(show&&!visible){alpha(0);visibility(true);}disabled(!show);
        if(!animate){if(show)alpha(1);else visibility(false);}
    }
    public void Update(bool visible,bool disabled,float opacity,float increment,Action<bool> visibility,Action<float> alpha)
    {
        if(!disabled){if(opacity<1)alpha(Math.Min(opacity+increment,1));}
        else if(visible){if(opacity>0)alpha(Math.Max(opacity-increment,0));else{visibility(false);visible=false;}}
        Frame=visible?unchecked(Frame+1):0;
    }
}
