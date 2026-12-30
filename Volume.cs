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

    public static float Get() { Endpoint().Get(out var v); return v; }
    public static void Set(float v) => Endpoint().Set(v, IntPtr.Zero);
}
