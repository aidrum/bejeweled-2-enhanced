namespace Sexy;

public sealed record BlitzEffectDrawCalls(Action<int,int> Translate,Action<int> DrawMode,Action<bool> Colorize,
    Action<NativeColor> Color,Action<uint,int,int,int> ImageCel,Action<int> DeferOverlay);

public sealed partial class BlitzEffectsManagerState
{
    // Normal Draw0xae6ec and one-argument overlay body0xae73c. These wrappers
    // translate the caller's graphics directly; the owning widget traversal
    // supplies graphics push/pop and the actual WidgetManager identity.
    public void DrawNative(bool hasWidgetManager,BlitzEffectDrawCalls calls)
    {
        var board=Board??throw new InvalidOperationException("Native effects Draw requires its board.");
        calls.Translate(board.Int(0x100),board.Int(0x104));DrawEffectsNative(0,calls);
        if(hasWidgetManager)calls.DeferOverlay(1);
    }
    public void DrawOverlayNative(BlitzEffectDrawCalls calls)
    {
        var board=Board??throw new InvalidOperationException("Native effects overlay requires its board.");
        calls.Translate(board.Int(0x100),board.Int(0x104));DrawEffectsNative(1,calls);
    }

    // Complete DoDraw0xae4e0. The target does a single type-ordered pass, has
    // an empty custom draw, and mutates manager alpha once for every eligible
    // noncustom entry, even unknown/invisible types. Keep that mutation and
    // its raw color requests; Live's two-pass rendering is not applicable.
    public void DrawEffectsNative(byte overlay,BlitzEffectDrawCalls calls)
    {
        foreach(var entry in entries)
        {
            var p=entry.Effect.Storage;int type=p.Int(0);
            if(p.Byte(4)!=overlay||type==1)continue;
            if(Board is {} board)Storage.Float(0xbc,Storage.Float(0xbc)*(1f-board.Float(0x107c)));
            int frame=p.Int(0x34);
            switch(type)
            {
                case 0 when frame>0:
                    calls.DrawMode(1);
                    calls.ImageCel(0x2f62c8,Word((double)p.Float(8)-18.75d),Word((double)p.Float(0xc)-18.75d),frame);
                    calls.DrawMode(0);break;
                case 2:
                    calls.Colorize(true);calls.Color(Color(p));
                    calls.ImageCel(0x2f61f0,Word(p.Float(8)),Word(p.Float(0xc)),frame);
                    calls.Colorize(false);break;
                case 3:
                    calls.DrawMode(1);calls.Colorize(true);calls.Color(Color(p));
                    calls.ImageCel(0x2f62d0,unchecked(Word(p.Float(8))-9),unchecked(Word(p.Float(0xc))-9),frame);
                    calls.Colorize(false);calls.DrawMode(0);break;
            }
        }
    }
    private static NativeColor Color(CEffectState p)=>new(p.Int(0x60),p.Int(0x64),p.Int(0x68),p.Int(0x6c));
    private static int Word(double value)
    {if(double.IsNaN(value))return 0;if(value>=2147483648d)return int.MaxValue;if(value<=-2147483648d)return int.MinValue;return unchecked((int)value);}
}
