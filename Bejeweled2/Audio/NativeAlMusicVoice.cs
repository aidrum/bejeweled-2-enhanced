using System.Reflection;
using System.Runtime.InteropServices;

namespace Sexy;

// Music owns a thread-local OpenAL context, independent of MonoGame's frame
// pump and SFX master volume. NativeTrackerMusic still owns cues/envelopes.
internal sealed class NativeAlMusicVoice : ITrackerMusicVoice
{
    private IntPtr device,context;
    private uint source;
    private readonly Queue<uint> buffers=[];
    private SetThreadContext? setThreadContext;
    public long ProcessedBuffers {get;private set;}
    public int QueuedBuffers=>buffers.Count;
    public float Gain {get{Al.alGetSourcef(source,0x100a,out float value);return value;}}
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate byte SetThreadContext(IntPtr context);
    static NativeAlMusicVoice()=>NativeLibrary.SetDllImportResolver(typeof(NativeAlMusicVoice).Assembly,Resolve);
    private static IntPtr Resolve(string name,Assembly assembly,DllImportSearchPath? path)
    {
        if(name!="openal")return IntPtr.Zero;
        string file=OperatingSystem.IsWindows()?Path.Combine(AppContext.BaseDirectory,"runtimes","win-x64","native","openal.dll"):"libopenal.so";
        return NativeLibrary.Load(file);
    }
    public NativeAlMusicVoice()
    {
        try
        {
            device=Al.alcOpenDevice(IntPtr.Zero);if(device==IntPtr.Zero)throw new InvalidOperationException("Could not open the music audio device.");
            context=Al.alcCreateContext(device,IntPtr.Zero);if(context==IntPtr.Zero)throw new InvalidOperationException("Could not create the music audio context.");
            IntPtr proc=Al.alcGetProcAddress(device,"alcSetThreadContext");if(proc==IntPtr.Zero)throw new NotSupportedException("The packaged OpenAL must support thread-local contexts.");
            setThreadContext=Marshal.GetDelegateForFunctionPointer<SetThreadContext>(proc);
            if(setThreadContext(context)==0)throw new InvalidOperationException("Could not bind the music context to its thread.");
            Al.alGenSources(1,out source);Check();Al.alSourcei(source,0x202,1);Al.alSourcef(source,0x100a,0);Check();
        }
        catch{Dispose();throw;}
    }
    public void SetGain(float value){Al.alSourcef(source,0x100a,value);Check();}
    public void Pause(){Al.alSourcePause(source);Check();}
    public void Resume()
    {if(buffers.Count==0)return;Al.alGetSourcei(source,0x1010,out int state);if(state!=0x1012)Al.alSourcePlay(source);Check();}
    public void Submit(byte[] data,int count)
    {
        Al.alGenBuffers(1,out uint buffer);Check();
        try{Al.alBufferData(buffer,0x1103,data,count,OpenMptModule.SampleRate);Check();Al.alSourceQueueBuffers(source,1,ref buffer);Check();buffers.Enqueue(buffer);}
        catch{Al.alDeleteBuffers(1,ref buffer);throw;}
    }
    public void RetireProcessed()
    {
        Al.alGetSourcei(source,0x1016,out int processed);Check();
        for(int i=0;i<processed;i++)
        {
            Al.alSourceUnqueueBuffers(source,1,out uint buffer);Check();
            if(buffers.Dequeue()!=buffer)throw new InvalidOperationException("Music buffer queue lost ordering.");
            Al.alDeleteBuffers(1,ref buffer);Check();ProcessedBuffers++;
        }
    }
    public void Reset()
    {Al.alSourceStop(source);Al.alSourcei(source,0x1009,0);Check();while(buffers.TryDequeue(out uint buffer))Al.alDeleteBuffers(1,ref buffer);Check();}
    private static void Check(){int error=Al.alGetError();if(error!=0)throw new InvalidOperationException($"Music OpenAL error 0x{error:x}.");}
    public void Dispose()
    {
        if(source!=0){Reset();Al.alDeleteSources(1,ref source);source=0;}
        if(context!=IntPtr.Zero){setThreadContext?.Invoke(IntPtr.Zero);Al.alcDestroyContext(context);context=IntPtr.Zero;}
        if(device!=IntPtr.Zero){Al.alcCloseDevice(device);device=IntPtr.Zero;}
    }
    private static class Al
    {
        private const string Library="openal";
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr alcOpenDevice(IntPtr name);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern byte alcCloseDevice(IntPtr device);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr alcCreateContext(IntPtr device,IntPtr attributes);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alcDestroyContext(IntPtr context);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]internal static extern IntPtr alcGetProcAddress(IntPtr device,string name);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern int alGetError();
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alGenSources(int count,out uint source);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alDeleteSources(int count,ref uint source);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alSourcei(uint source,int parameter,int value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alSourcef(uint source,int parameter,float value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alGetSourcei(uint source,int parameter,out int value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alGetSourcef(uint source,int parameter,out float value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alSourcePlay(uint source);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alSourcePause(uint source);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alSourceStop(uint source);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alGenBuffers(int count,out uint buffer);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alDeleteBuffers(int count,ref uint buffer);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alBufferData(uint buffer,int format,byte[] data,int bytes,int rate);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alSourceQueueBuffers(uint source,int count,ref uint buffer);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void alSourceUnqueueBuffers(uint source,int count,out uint buffer);
    }
}
