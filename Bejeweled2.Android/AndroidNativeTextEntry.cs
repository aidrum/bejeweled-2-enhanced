using System;
using Android.App;
using Android.Content;
using Android.Text;
using Android.Util;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using Sexy;

namespace Bejeweled2.Android;

// Platform replacement for the original EditManager's UITextField. The game
// still owns the field bounds, eight-character gate and completion listener.
internal sealed class AndroidNativeTextEntry : IDisposable
{
    private readonly Activity activity;
    private readonly FrameLayout container;
    private NativeEditText field;
    private Action<string> completed;
    public AndroidNativeTextEntry(Activity activity,FrameLayout container)
    {
        this.activity=activity;this.container=container;
        EditManager.TextPromptHandler=(text,done)=>activity.RunOnUiThread(()=>Open(text,done));
    }
    private void Open(string text,Action<string> done)
    {
        if(field!=null)return;
        completed=done;var manager=EditManager.GetManager();var bounds=manager.mBounds;
        var scale=GlobalStaticVars.gSexyAppBase.mScreenScales;float ratio=scale.mScaleFactor;
        field=new NativeEditText(activity,()=>Finish(true));
        field.SetSingleLine(true);field.ImeOptions=ImeAction.Done;
        field.InputType=InputTypes.ClassText|InputTypes.TextVariationPersonName;
        field.SetTextColor(global::Android.Graphics.Color.Black);field.SetBackgroundColor(global::Android.Graphics.Color.White);
        field.SetTextSize(ComplexUnitType.Px,22f*ratio);field.SetPadding((int)(4*ratio),0,0,0);
        if(manager.mMaxChars>0)field.SetFilters(new IInputFilter[]{new InputFilterLengthFilter(manager.mMaxChars)});
        field.Text=text;
        field.EditorAction+=(_,args)=>{if(args.ActionId==ImeAction.Done){args.Handled=true;Finish(true);}};
        var frame=new FrameLayout.LayoutParams(Math.Max(1,(int)(bounds.mWidth*ratio)),Math.Max(1,(int)(bounds.mHeight*ratio)))
        {LeftMargin=(int)(bounds.mX*ratio+scale.mTransX),TopMargin=(int)(bounds.mY*ratio+scale.mTransY),Gravity=GravityFlags.Top|GravityFlags.Left};
        container.AddView(field,frame);field.RequestFocus();field.SetSelection(field.Text.Length);
        field.Post(()=>{if(field!=null)((InputMethodManager)activity.GetSystemService(Context.InputMethodService)).ShowSoftInput(field,ShowFlags.Implicit);});
    }
    private void Finish(bool submit)
    {
        if(field==null)return;
        var previous=field;string value=previous.Text;var done=completed;field=null;completed=null;
        ((InputMethodManager)activity.GetSystemService(Context.InputMethodService)).HideSoftInputFromWindow(previous.WindowToken,HideSoftInputFlags.None);
        container.RemoveView(previous);previous.Dispose();done?.Invoke(submit?value:null);
    }
    public void Dispose(){EditManager.TextPromptHandler=null;Finish(false);}
    private sealed class NativeEditText(Context context,Action finish):EditText(context)
    {
        public override bool OnKeyPreIme(Keycode keyCode,KeyEvent e)
        {
            if(keyCode==Keycode.Back){if(e.Action==KeyEventActions.Up)finish();return true;}
            return base.OnKeyPreIme(keyCode,e);
        }
    }
}
