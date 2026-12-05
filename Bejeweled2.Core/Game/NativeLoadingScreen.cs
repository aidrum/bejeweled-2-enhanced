namespace Sexy;

// LoadingScreen +0x94, Update0x5560c, Draw0x554c8. Resource work belongs
// to the host; the original spinner follows displayed loading progress.
public sealed class NativeLoadingScreen
{
    public float Progress {get;private set;}
    public void Update(double loadingProgress)
    {
        float target=(float)loadingProgress;
        if(target<=Progress)return;
        float next=Progress+BitConverter.Int32BitsToSingle(0x3dcccccd); // literal0x55660: .1f
        if(next<=target)target=next;
        Progress=target;
    }
    public double RingAngle=>(double)(Progress*-2f)*Math.PI; // literal0x55604
}
