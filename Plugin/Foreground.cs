using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace ShiftLab {
 internal sealed class Foreground {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    IntPtr window;
    uint process;
    GameProcesses targets;
    bool accepted;
    internal uint Read(GameProcesses game){
        if(!game.Known){accepted=false;window=IntPtr.Zero;return 0;}
        IntPtr hwnd=GetForegroundWindow();
        if(hwnd==IntPtr.Zero||GetWindowThreadProcessId(hwnd,out uint pid)==0||pid==0)return 0;
        if(window!=hwnd||process!=pid||targets!=game){
            window=hwnd;process=pid;targets=game;accepted=false;
            try{
                using(var p=Process.GetProcessById((int)pid))accepted=game.Match(p.ProcessName);
            }catch{window=IntPtr.Zero;}
        }
        return accepted?pid:0;
    }
    internal bool Current(){
        return accepted&&window!=IntPtr.Zero&&window==GetForegroundWindow()&&
            GetWindowThreadProcessId(window,out uint pid)!=0&&pid==process;
    }
 }
}
