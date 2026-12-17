using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using OffDuty.Desktop;

internal static class Identity
{
    [DllImport("kernel32", CharSet=CharSet.Unicode, SetLastError=true)]
    private static extern IntPtr LoadLibraryEx(string name, IntPtr reserved, uint flags);
    [DllImport("kernel32")] private static extern bool FreeLibrary(IntPtr module);
    [DllImport("kernel32", CharSet=CharSet.Unicode)]
    private static extern IntPtr FindResource(IntPtr module, IntPtr id, IntPtr type);
    [DllImport("kernel32")] private static extern IntPtr LoadResource(IntPtr module, IntPtr item);
    [DllImport("kernel32")] private static extern IntPtr LockResource(IntPtr handle);
    [DllImport("user32", CharSet=CharSet.Unicode)]
    private static extern uint PrivateExtractIcons(string file, int index, int cx, int cy,
        out IntPtr icon, out uint id, uint count, uint flags);
    [DllImport("user32")] private static extern bool DestroyIcon(IntPtr icon);

    private static void Assert(bool truth, string reason)
    {
        if (!truth) throw new InvalidDataException(reason);
    }

    [STAThread]
    public static int Main()
    {
        try
        {
            string path = typeof(OfficeWindow).Assembly.Location;
            IntPtr module = LoadLibraryEx(path, IntPtr.Zero, 2);
            Assert(module != IntPtr.Zero, "Cannot read PE resources");
            var sizes = new Dictionary<int, int>();
            try
            {
                // .NET Framework csc writes the IDI_APPLICATION group.
                IntPtr group = FindResource(module, (IntPtr)32512, (IntPtr)14);
                Assert(group != IntPtr.Zero, "No embedded icon group");
                var start = LockResource(LoadResource(module, group));
                int count = Marshal.ReadInt16(start, 4);
                for (int i=0; i<count; ++i)
                {
                    int loc = 6 + 14*i;
                    int width = Marshal.ReadByte(start, loc);
                    Assert(width == Marshal.ReadByte(start, loc+1), "Non-square icon");
                    sizes.Add(width==0 ? 256 : width, Marshal.ReadInt16(start, loc+12));
                }
            }
            finally { FreeLibrary(module); }
            foreach (int side in new[] {16,32,48,256})
            {
                Assert(sizes.ContainsKey(side), "Missing embedded resolution " + side);
                IntPtr handle;
                uint id;
                Assert(PrivateExtractIcons(path,0,side,side,out handle,out id,1,0)==1 &&
                    handle!=IntPtr.Zero, "Cannot decode application icon");
                try
                {
                    Assert(id == sizes[side], "Windows upscaled a different entry instead");
                    using (var icon = Icon.FromHandle(handle))
                    using (var image = icon.ToBitmap())
                    {
                        Assert(image.Width == side && image.Height == side, "Wrong decoded size");
                        Save(image,"app-"+side);
                    }
                }
                finally { DestroyIcon(handle); }
            }
            using (var form = new OfficeWindow {ShowInTaskbar=false})
            {
                Assert(!form.Visible && !form.ContainsFocus && form.Icon!=null, "Missing hidden form icon");
                using (var image = form.Icon.ToBitmap()) Save(image,"form");
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void Save(Bitmap image,string name)
    {
        int transparent = 0, amber = 0, teal = 0;
        for (int y=0;y<image.Height;++y)
        for (int x=0;x<image.Width;++x)
        {
            Color c=image.GetPixel(x,y);
            if (c.A<64) ++transparent;
            else if (c.R>=200 && c.G>=110 && c.B<100) ++amber;
            else if (c.G>c.R+40 && c.B>c.R+35) ++teal;
        }
        image.Save(name+".png", System.Drawing.Imaging.ImageFormat.Png);
        Console.WriteLine("{0}: {1}px, transparent={2}, amber={3}, teal={4}",
            name,image.Width,transparent,amber,teal);
        int area=image.Width*image.Height;
        Assert(transparent>=area/50 && amber>=area/30 && teal>=area/6, "Lost icon colors or transparency");
    }
}
