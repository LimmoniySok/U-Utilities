using System.Runtime.InteropServices;

namespace Island;

// Системная громкость через Windows Core Audio
static class Volume
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerator { void Skip(); void GetDefault(int flow, int role, out IDevice device); }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice { void Activate(ref Guid iid, int context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object result); }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEndpoint
    {
        void Skip1(); void Skip2(); void Skip3(); void Skip4();
        void Set(float level, IntPtr context);
        void Skip5();
        void Get(out float level);
    }

    static IEndpoint Endpoint()
    {
        ((IEnumerator)new Enumerator()).GetDefault(0, 1, out var device);
        var iid = typeof(IEndpoint).GUID;
        device.Activate(ref iid, 23, IntPtr.Zero, out var result);
        return (IEndpoint)result;
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IManager { void Skip1(); void Skip2(); void GetEnumerator(out ISessions sessions); }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessions { void GetCount(out int count); void Get(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session); }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISession
    {
        void S1(); void S2(); void S3(); void S4(); void S5(); void S6(); void S7(); void S8(); void S9(); void S10(); void S11();
        [PreserveSig] int GetProcessId(out uint id);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAppVolume
    {
        void SetVolume(float level, IntPtr context);
        void GetVolume(out float level);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr context);
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    // Все приложения, у которых есть звук на основном устройстве
    public static List<(uint Pid, IAppVolume Volume)> Apps()
    {
        ((IEnumerator)new Enumerator()).GetDefault(0, 1, out var device);
        var iid = typeof(IManager).GUID;
        device.Activate(ref iid, 23, IntPtr.Zero, out var result);
        ((IManager)result).GetEnumerator(out var sessions);
        sessions.GetCount(out int count);
        var list = new List<(uint, IAppVolume)>();
        for (int i = 0; i < count; i++)
        {
            sessions.Get(i, out var s);
            ((ISession)s).GetProcessId(out uint pid);
            list.Add((pid, (IAppVolume)s));
        }
        return list;
    }

    public static float Get() { Endpoint().Get(out var v); return v; }
    public static void Set(float v) => Endpoint().Set(v, IntPtr.Zero);
}
