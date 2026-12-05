using System.Runtime.InteropServices;

namespace Sexy;

// Host decoder adaptation. Tracker cue/fade state belongs to NativeTrackerMusic;
// libopenmpt replaces FMOD's IT mixer, so PCM is not claimed to be FMOD-identical.
public sealed class OpenMptModule : IDisposable
{
    private IntPtr module;
    private IntPtr extension;
    private SetFactor? setTempoFactor;
    private SetChannel? setChannelVolume;
    private SetInteger? setTempo;
    private GetChannel? getChannelVolume;
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate int SetInteger(IntPtr extension,int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate double GetChannel(IntPtr extension,int channel);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate int SetFactor(IntPtr extension,double value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate int SetChannel(IntPtr extension,int channel,double value);
    public const int SampleRate=44100;
    public OpenMptModule(byte[] data,bool interactive=false)
    {
        int error;IntPtr message;
        if(interactive)
        {
            extension=Native.openmpt_module_ext_create_from_memory(data,(nuint)data.Length,IntPtr.Zero,IntPtr.Zero,
                IntPtr.Zero,IntPtr.Zero,out error,out message,IntPtr.Zero);
            if(extension!=IntPtr.Zero)module=Native.openmpt_module_ext_get_module(extension);
        }
        else module=Native.openmpt_module_create_from_memory2(data,(nuint)data.Length,IntPtr.Zero,IntPtr.Zero,
            IntPtr.Zero,IntPtr.Zero,out error,out message,IntPtr.Zero);
        string? detail=message==IntPtr.Zero?null:Marshal.PtrToStringUTF8(message);
        if(message!=IntPtr.Zero)Native.openmpt_free_string(message);
        if(module==IntPtr.Zero)throw new InvalidDataException($"libopenmpt could not load tracker module ({error}): {detail}");
        // No additional library fade after the original controller's envelope.
        Native.openmpt_module_ctl_set_text(module,"play.at_end","stop");
        if(interactive)
        {
            if(Native.openmpt_module_ext_get_interface(extension,"interactive",out var functions,(nuint)Marshal.SizeOf<Interactive>())==0)
            {Dispose();throw new NotSupportedException("libopenmpt interactive controls are unavailable.");}
            setTempoFactor=Marshal.GetDelegateForFunctionPointer<SetFactor>(functions.SetTempoFactor);
            setChannelVolume=Marshal.GetDelegateForFunctionPointer<SetChannel>(functions.SetChannelVolume);
            setTempo=Marshal.GetDelegateForFunctionPointer<SetInteger>(functions.SetTempo);
            getChannelVolume=Marshal.GetDelegateForFunctionPointer<GetChannel>(functions.GetChannelVolume);
        }
    }
    public int CurrentOrder=>Native.openmpt_module_get_current_order(Handle);
    public int CurrentRow=>Native.openmpt_module_get_current_row(Handle);
    public int OrderCount=>Native.openmpt_module_get_num_orders(Handle);
    public int ChannelCount=>Native.openmpt_module_get_num_channels(Handle);
    public int CurrentTempo=>Native.openmpt_module_get_current_tempo(Handle);
    public void SeekOrder(int order)=>Native.openmpt_module_set_position_order_row(Handle,order,0);
    public void SeekOrderRow(int order,int row)=>Native.openmpt_module_set_position_order_row(Handle,order,row);
    public void SetTempoFactor(double value)
    {if(setTempoFactor is null||setTempoFactor(extension,value)==0)throw new InvalidOperationException("Unable to set tracker tempo factor.");}
    public void SetChannelVolume(int channel,double value)
    {if(setChannelVolume is null||setChannelVolume(extension,channel,value)==0)throw new InvalidOperationException("Unable to set tracker channel volume.");}
    public double GetChannelVolume(int channel)=>getChannelVolume?.Invoke(extension,channel)??throw new InvalidOperationException("Interactive module required.");
    public void SetTempo(int value)
    {if(setTempo is null||setTempo(extension,value)==0)throw new InvalidOperationException("Unable to set tracker tempo.");}
    public void SetLoopCount(int count)=>Native.openmpt_module_set_repeat_count(Handle,count);
    // The buffer contains little-endian, signed PCM16 stereo, as MonoGame expects.
    public int Read(byte[] buffer)
    {
        if(buffer.Length%4!=0)throw new ArgumentException("Stereo PCM16 buffer must contain complete frames.",nameof(buffer));
        return checked((int)Native.openmpt_module_read_interleaved_stereo(Handle,SampleRate,(nuint)(buffer.Length/4),buffer)*4);
    }
    private IntPtr Handle=>module!=IntPtr.Zero?module:throw new ObjectDisposedException(nameof(OpenMptModule));
    public void Dispose()
    {
        if(extension!=IntPtr.Zero){Native.openmpt_module_ext_destroy(extension);extension=IntPtr.Zero;module=IntPtr.Zero;}
        else if(module!=IntPtr.Zero){Native.openmpt_module_destroy(module);module=IntPtr.Zero;}
        GC.SuppressFinalize(this);
    }
    ~OpenMptModule(){Dispose();}
    // libopenmpt0.8.10 libopenmpt_ext.h interactive ABI:16 function pointers,
    // using pointer-sized fields on both32-bit and64-bit Android/Windows hosts.
    [StructLayout(LayoutKind.Sequential)]private struct Interactive
    {
        public IntPtr SetSpeed,SetTempo,SetTempoFactor,GetTempoFactor,SetPitchFactor,GetPitchFactor;
        public IntPtr SetGlobalVolume,GetGlobalVolume,SetChannelVolume,GetChannelVolume;
        public IntPtr SetChannelMute,GetChannelMute,SetInstrumentMute,GetInstrumentMute,PlayNote,StopNote;
    }
    private static class Native
    {
#if IOS
        private const string Library="__Internal"; // Statically linked into the iOS executable.
#else
        private const string Library="libopenmpt";
#endif
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr openmpt_module_create_from_memory2(byte[] data,nuint size,IntPtr log,IntPtr logUser,IntPtr err,IntPtr errUser,out int error,out IntPtr message,IntPtr ctls);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void openmpt_free_string(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void openmpt_module_destroy(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern int openmpt_module_get_current_order(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern int openmpt_module_get_current_row(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern int openmpt_module_get_current_tempo(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern int openmpt_module_get_num_orders(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern int openmpt_module_get_num_channels(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern double openmpt_module_set_position_order_row(IntPtr value,int order,int row);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern int openmpt_module_set_repeat_count(IntPtr value,int count);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern nuint openmpt_module_read_interleaved_stereo(IntPtr value,int rate,nuint frames,[Out]byte[] output);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]internal static extern int openmpt_module_ctl_set_text(IntPtr value,string key,string text);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr openmpt_module_ext_create_from_memory(byte[] data,nuint size,IntPtr log,IntPtr logUser,IntPtr err,IntPtr errUser,out int error,out IntPtr message,IntPtr ctls);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr openmpt_module_ext_get_module(IntPtr value);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]internal static extern int openmpt_module_ext_get_interface(IntPtr value,string name,out Interactive functions,nuint size);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]internal static extern void openmpt_module_ext_destroy(IntPtr value);
    }
}
