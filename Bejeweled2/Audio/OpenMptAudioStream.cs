namespace Sexy;

internal readonly record struct MusicOutputSnapshot(long SubmittedFrames,long ProcessedBuffers,int QueuedBuffers,float Gain,bool Paused);

// Both decoding and processed-buffer retirement run here. MonoGame's dynamic
// instance queue only retires buffers during game frames, stalling on resize.
internal sealed class OpenMptAudioStream : IDisposable
{
    private readonly object gate=new();
    private readonly AutoResetEvent wake=new(false);
    private readonly TaskCompletionSource ready=new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Thread thread;
    private bool running=true,started,paused,finished;
    private int generation;
    private OpenMptModule? module;
    private PcBlitzMusicPlayback? pcBlitz;
    private float volume;
    private MusicOutputSnapshot snapshot;
    public MusicOutputSnapshot Snapshot {get{lock(gate)return snapshot;}}
    public OpenMptAudioStream()
    {
        thread=new Thread(Stream){IsBackground=true,Name="Bejeweled tracker output"};thread.Start();
        ready.Task.GetAwaiter().GetResult();
    }
    public int CreatePaused(byte[] data)
    {lock(gate){Clear();module=new(data);return 1;}}
    public void StartPcBlitz(byte[] data,string config,float gain,bool isPaused,string song)
    {
        lock(gate)
        {
            Clear();module=new(data,true);pcBlitz=new(module,config,song);
            module.SetLoopCount(-1);volume=gain;paused=isPaused;started=true;
        }
        wake.Set();
    }
    public void UpdatePcBlitz(int score,int displayedScore,bool ending)
    {lock(gate)pcBlitz?.Update(score,displayedScore,ending);}
    public void SeekOrder(int order){lock(gate)module?.SeekOrder(order);}
    public void SetLoopCount(int count){lock(gate)module?.SetLoopCount(count);}
    public void SetVolume(float value){lock(gate)volume=float.IsFinite(value)?Math.Clamp(value,0,1):0;wake.Set();}
    public void SetPaused(bool value){lock(gate){paused=value;if(!value)started=true;}wake.Set();}
    public void Stop(){lock(gate)Clear();wake.Set();}
    private void Clear(){module?.Dispose();module=null;pcBlitz=null;started=false;paused=false;finished=false;generation=unchecked(generation+1);}
    private void Stream()
    {
        try
        {
            using ITrackerMusicVoice voice=OperatingSystem.IsIOS()?new IosAudioQueueVoice():new NativeAlMusicVoice();
            int activeGeneration=-1;long frames=0;
            ready.SetResult();
            while(true)
            {
                wake.WaitOne(10);
                lock(gate)
                {
                    if(!running)return;
                    try
                    {
                        if(activeGeneration!=generation){voice.Reset();activeGeneration=generation;}
                        voice.SetGain(volume);voice.RetireProcessed();
                        if(paused)voice.Pause();
                        else if(started && module is not null)
                        {
                            while(voice.QueuedBuffers<4 && !finished)
                            {
                                pcBlitz?.Apply(module);
                                // Observe every tracker row for the PC Break
                                // event, rather than decoding186ms ahead.
                                byte[] buffer=new byte[(pcBlitz is null?2048:512)*4];int bytes=module.Read(buffer);
                                if(bytes==0){finished=true;break;}
                                voice.Submit(buffer,bytes);frames+=bytes/4;
                            }
                            voice.Resume();
                        }
                        snapshot=new(frames,voice.ProcessedBuffers,voice.QueuedBuffers,voice.Gain,paused);
                    }
                    catch(Exception e){Console.Error.WriteLine("Tracker streaming failed: "+e);Clear();}
                }
            }
        }
        catch(Exception e){ready.TrySetException(e);Console.Error.WriteLine("Tracker output failed: "+e);}
    }
    public void Dispose()
    {lock(gate){if(!running)return;running=false;}wake.Set();thread.Join();lock(gate)Clear();wake.Dispose();}
}
