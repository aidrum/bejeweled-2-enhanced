namespace Sexy;

public sealed record BlitzPointsOverlayCalls(Action Push,Action Pop,Action<int,int> Translate,
    Action<NativeColor> Color,NativeColor White,Action<BlitzPointData> DrawPoint);

public sealed partial class BlitzPointsManagerState
{
    // Complete derived constructor0xac864 after the required Widget ctor.
    // Unassigned bytes and the base Widget initialization remain explicit.
    public void ConstructNative(Action<BlitzPointsManagerState> initializeWidget)
    {
        initializeWidget(this);Storage.Byte(0x34,1);
        for(int offset=0x78;offset<=0x80;offset+=4)Storage.Int(offset,0);
        Points.Clear();pointData.Clear();Storage.Byte(0x49,0);Storage.Byte(0x35,0);Storage.Byte(0x84,0);
    }

    // Complete Update0xac7b8. Deletion precedes vector erase; dirty follows
    // erase, and the following element is updated in this same frame.
    public void UpdateNative(Action<BlitzPointData> updatePoint,Action<BlitzPointData> destroyPoint,Action markDirty)
    {
        if(Storage.Byte(0x84)!=0)return;
        int index=0;while(index<Points.Count)
        {
            var raw=Points[index];var point=Data(raw);updatePoint(point);
            if(raw.Byte(0x18d)==0){index++;continue;}
            destroyPoint(point);Points.RemoveAt(index);pointData.Remove(raw);markDirty();
        }
    }
    public void UpdateNative(Func<uint,string,int> width,Func<double,double,double> pow,
        Action<object> destroyImage,Action markDirty)=>
        UpdateNative(p=>p.UpdateNative(width,pow),p=>p.DestroyNative(destroyImage),markDirty);

    // Draw0xabf9c -> Widget::DeferOverlay0x169a94; no direct point draw.
    public void DrawNative(Action<int> deferOverlay)=>deferOverlay(1);

    // Complete normal overlay0xabfb0. Priority is unused. Native White is
    // a framework color global supplied by the owning app/resource binding.
    public void DrawOverlayNative(BlitzPointsOverlayCalls calls)
    {
        calls.Push();calls.Translate(Storage.Int(0x88),Storage.Int(0x8c));calls.Color(calls.White);
        for(int index=0;index<Points.Count;index++)calls.DrawPoint(Data(Points[index]));calls.Pop();
    }

    // Both successful destructor bodies0xad614/0xad76c pop from the back
    // after destroying each nonnull point, then destroy the base Widget.
    // Native vector/object frees become CLR ownership, not resource callbacks.
    public void DestroyNative(Action<BlitzPointData> destroyPoint,Action destroyWidget)
    {
        while(Points.Count!=0)
        {
            var raw=Points[^1];if(raw is not null)destroyPoint(Data(raw));
            Points.RemoveAt(Points.Count-1);if(raw is not null)pointData.Remove(raw);
        }
        destroyWidget();
    }
}

public sealed partial class BlitzPointData
{
    // Successful deleting/nondeleting destructor0xad388/0xad8b8. The native
    // first-three image delete order is observable; five color vectors/text
    // and object allocation use CLR ownership once references are released.
    public void DestroyNative(Action<object> destroyImage)
    {for(int i=0;i<3;i++)if(Images[i] is { } image)destroyImage(image);}
}
