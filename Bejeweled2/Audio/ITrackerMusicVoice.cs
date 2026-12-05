namespace Sexy;

internal interface ITrackerMusicVoice : IDisposable
{
    long ProcessedBuffers {get;}
    int QueuedBuffers {get;}
    float Gain {get;}
    void SetGain(float value);
    void Pause();
    void Resume();
    void Submit(byte[] data,int count);
    void RetireProcessed();
    void Reset();
}
