using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Independent QA tool. Only read an invisible private game's current back buffer.
// No desktop capture, microphone, system audio or hooks.
sealed class GlMovie : IDisposable {
    [DllImport("opengl32")] static extern IntPtr wglGetCurrentContext();
    [DllImport("opengl32")] static extern IntPtr wglGetCurrentDC();
    [DllImport("user32")] static extern IntPtr WindowFromDC(IntPtr dc);
    [DllImport("opengl32")] static extern uint glGetError();
    [DllImport("opengl32")] static extern void glReadBuffer(uint which);
    [DllImport("opengl32")] static extern void glReadPixels(int x,int y,int width,int height,uint format,uint type,IntPtr data);
    readonly Form source;
    readonly Size size;
    readonly Process encoder;
    readonly Stream stream;
    readonly byte[] bgra;
    GCHandle buffer;
    readonly IntPtr context;
    readonly string target;
    readonly StringBuilder messages=new StringBuilder();
    public int Frames {get;private set;}
    bool closed;


    static string Quote(string s){
        if(s.IndexOf('"')>=0||s.IndexOf('\n')>=0||s.IndexOf('\r')>=0)throw new ArgumentException("filename");
        return "\""+s+"\"";
    }
    void Validate(){
        if(source==null||source.IsDisposed||source.Visible||source.ContainsFocus||source.ClientSize!=size||
           size.Width<2||size.Height<2||(size.Height&1)!=0||(size.Width&1)!=0)throw new InvalidOperationException("expected private hidden fixed-size client surface");
        if(context==IntPtr.Zero||context!=wglGetCurrentContext()||source.Handle!=WindowFromDC(wglGetCurrentDC()))
           throw new InvalidOperationException("expected current context on test window");
    }
    public GlMovie(Form client,string exe,string output,int rate,string audio=null) {


        source=client;
        context=wglGetCurrentContext();
        size=source.ClientSize;
        Validate();
        if(rate!=25&&rate!=50)throw new ArgumentException("use real-time 50 Hz or half-rate");
        target=Path.GetFullPath(output);
        if(File.Exists(target))throw new IOException("expected a new movie");
        string input=audio==null?"":" -i "+Quote(Path.GetFullPath(audio));
        string codec=audio==null?" -an":" -c:a aac -b:a 192k -ar 48000";
        string args="-n -hide_banner -loglevel error -f rawvideo -video_size "+size.Width+"x"+size.Height+
            " -pixel_format bgra -framerate "+rate+" -i pipe:0"+input+
            " -vf vflip,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p"+
            " -c:v libx264 -preset fast -crf 16 -g "+(rate*2)+" -threads 6"+
            " -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv"+codec+
            " -movflags +faststart "+Quote(target);
        bgra=new byte[checked(size.Width*size.Height*4)];
        encoder=new Process {StartInfo=new ProcessStartInfo(Path.GetFullPath(exe),args){
            CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardError=true}};
        encoder.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(messages)messages.AppendLine(e.Data);};
        if(!encoder.Start())throw new Exception("FFmpeg launch failed");
        encoder.BeginErrorReadLine();
        stream=encoder.StandardInput.BaseStream;
        buffer=GCHandle.Alloc(bgra,GCHandleType.Pinned);
    }
    public void Capture(){
        if(closed)throw new ObjectDisposedException("GlMovie");
        Validate();
        if(glGetError()!=0)throw new Exception("unresolved GL error before capture");
        glReadBuffer(0x0405);
        glReadPixels(0,0,size.Width,size.Height,0x80e1,0x1401,buffer.AddrOfPinnedObject());
        if(glGetError()!=0)throw new Exception("GL back buffer read failed");
        stream.Write(bgra,0,bgra.Length);

        ++Frames;
    }
    public void Dispose(){
        if(closed)return;
        closed=true;
        try{
            if(buffer.IsAllocated)buffer.Free();
            stream.Dispose();
            if(!encoder.WaitForExit(60000)) {
                if(!encoder.HasExited)encoder.Kill();
                encoder.WaitForExit(2000);
                throw new TimeoutException("Timed out finalizing private QA recording");
            }
            encoder.WaitForExit();
            if(encoder.ExitCode!=0||Frames==0||!File.Exists(target)||new FileInfo(target).Length<1000)
                throw new Exception("capture failed "+encoder.ExitCode+" "+messages);
            Console.WriteLine("Captured "+Frames+" back-buffer frames, "+size.Width+"x"+size.Height+" at "+target);
        }finally{encoder.Dispose();}
    }
}
