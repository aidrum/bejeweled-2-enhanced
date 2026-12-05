using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Sexy;

// iOS output for the existing tracker worker. AudioQueue owns playback and
// returns completed buffers on its own thread, independently of game frames.
internal sealed unsafe class IosAudioQueueVoice : ITrackerMusicVoice
{
    private IntPtr queue;
    private GCHandle owner;
    private readonly ConcurrentQueue<IntPtr> completed=new();
    private readonly HashSet<IntPtr> buffers=[];
    private bool playing;
    public long ProcessedBuffers {get;private set;}
    public int QueuedBuffers=>buffers.Count;
    public float Gain {get;private set;}
    public IosAudioQueueVoice()
    {
        owner=GCHandle.Alloc(this);
        // kAudioFormatLinearPCM, signed packed little-endian PCM16 stereo.
        var format=new StreamFormat{Rate=OpenMptModule.SampleRate,Id=0x6c70636d,Flags=12,
            BytesPerPacket=4,FramesPerPacket=1,BytesPerFrame=4,Channels=2,Bits=16};
        try{Check(Native.AudioQueueNewOutput(ref format,&Returned,GCHandle.ToIntPtr(owner),IntPtr.Zero,IntPtr.Zero,0,out queue));}
        catch{if(owner.IsAllocated)owner.Free();throw;}
    }
    [UnmanagedCallersOnly(CallConvs=[typeof(CallConvCdecl)])]
    private static void Returned(IntPtr state,IntPtr queue,IntPtr buffer)
    {
        // No allocation-heavy work, native calls or exceptions on the callback.
        if(GCHandle.FromIntPtr(state).Target is IosAudioQueueVoice voice)voice.completed.Enqueue(buffer);
    }
    public void SetGain(float value){Check(Native.AudioQueueSetParameter(queue,1,value));Gain=value;}
    public void Pause(){if(!playing)return;Check(Native.AudioQueuePause(queue));playing=false;}
    public void Resume()
    {if(playing||buffers.Count==0)return;Check(Native.AudioQueueStart(queue,IntPtr.Zero));playing=true;}
    public void Submit(byte[] data,int count)
    {
        Check(Native.AudioQueueAllocateBuffer(queue,(uint)count,out IntPtr buffer));
        try
        {
            var native=(QueueBuffer*)buffer;Marshal.Copy(data,0,native->Data,count);native->Size=(uint)count;
            buffers.Add(buffer);Check(Native.AudioQueueEnqueueBuffer(queue,buffer,0,IntPtr.Zero));
        }
        catch{buffers.Remove(buffer);Native.AudioQueueFreeBuffer(queue,buffer);throw;}
    }
    public void RetireProcessed()
    {
        while(completed.TryDequeue(out var buffer))
            if(buffers.Remove(buffer)){Check(Native.AudioQueueFreeBuffer(queue,buffer));ProcessedBuffers++;}
    }
    public void Reset()
    {
        // Synchronous stop returns in-flight buffers before they are freed.
        Check(Native.AudioQueueStop(queue,1));playing=false;
        while(completed.TryDequeue(out _)){}
        foreach(var buffer in buffers)Check(Native.AudioQueueFreeBuffer(queue,buffer));buffers.Clear();
    }
    public void Dispose()
    {
        if(queue==IntPtr.Zero)return;
        // Synchronous disposal joins callbacks before releasing their GCHandle.
        Native.AudioQueueDispose(queue,1);queue=IntPtr.Zero;buffers.Clear();
        while(completed.TryDequeue(out _)){}
        if(owner.IsAllocated)owner.Free();
    }
    private static void Check(int status)
    {if(status!=0)throw new InvalidOperationException($"iOS tracker AudioQueue error {status}.");}
    [StructLayout(LayoutKind.Sequential)]private struct StreamFormat
    {public double Rate;public uint Id,Flags,BytesPerPacket,FramesPerPacket,BytesPerFrame,Channels,Bits,Reserved;}
    [StructLayout(LayoutKind.Sequential)]private struct QueueBuffer
    {public uint Capacity;public IntPtr Data;public uint Size;public IntPtr UserData;public uint PacketCapacity;public IntPtr Packets;public uint PacketCount;}
    private static class Native
    {
        private const string Library="/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";
        [DllImport(Library)]internal static extern int AudioQueueNewOutput(ref StreamFormat format,delegate* unmanaged[Cdecl]<IntPtr,IntPtr,IntPtr,void> callback,IntPtr user,IntPtr runLoop,IntPtr mode,uint flags,out IntPtr queue);
        [DllImport(Library)]internal static extern int AudioQueueAllocateBuffer(IntPtr queue,uint size,out IntPtr buffer);
        [DllImport(Library)]internal static extern int AudioQueueFreeBuffer(IntPtr queue,IntPtr buffer);
        [DllImport(Library)]internal static extern int AudioQueueEnqueueBuffer(IntPtr queue,IntPtr buffer,uint packets,IntPtr descriptions);
        [DllImport(Library)]internal static extern int AudioQueueStart(IntPtr queue,IntPtr time);
        [DllImport(Library)]internal static extern int AudioQueuePause(IntPtr queue);
        [DllImport(Library)]internal static extern int AudioQueueStop(IntPtr queue,byte immediate);
        [DllImport(Library)]internal static extern int AudioQueueDispose(IntPtr queue,byte immediate);
        [DllImport(Library)]internal static extern int AudioQueueSetParameter(IntPtr queue,uint parameter,float value);
    }
}
