using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
#if !OFFLINE_TEST
using System.IO.Ports;
using Microsoft.Win32;
#endif

namespace ShiftLab {
 // AB9 USB CDC. All configuration runs synchronously during exclusive acquisition,
 // before any DirectInput effect is created. Never called from a live force tick.
 internal static class BaseSetup {
    const byte Torque=0xa9, Flight=0x5d, Feedback=0x85, Intensity=0xae, Game=0x99;
    static readonly byte[] resistance={0xaf,0xb0,0xb1,0xb2};
    internal interface Link {
        void Send(byte[] bytes);
        int Next();
    }
    internal static byte[] Packet(byte group,byte address,params byte[] data){
        var bytes=new List<byte>{126,(byte)data.Length};
        int sum=13+126+data.Length;
        void Emit(byte b){bytes.Add(b);if(b==126)bytes.Add(b);}
        Emit(group);Emit(address);
        foreach(byte b in data)Emit(b);
        for(int i=2;i<bytes.Count;i++)sum+=bytes[i];
        Emit((byte)(sum&255));
        return bytes.ToArray();
    }
    static byte[] Read(Link port,byte group,byte[] request,Func<byte[],bool> match,Func<bool> stop){
        if(stop())throw new OperationCanceledException();
        port.Send(Packet(group,18,request));
        var time=Stopwatch.StartNew();
        int Get(){
            if(stop())throw new OperationCanceledException();
            if(time.ElapsedMilliseconds>450)throw new TimeoutException("AB9 read timeout");
            return port.Next();
        }
        while(true){
            if(Get()!=126)continue;
            int n=Get(); if(n>64)throw new InvalidDataException("AB9 response length");
            int sum=139+n;
            int Decode(bool body=true){
                int v=Get();
                if(v==126&&Get()!=126)throw new InvalidDataException("AB9 framing");
                if(body)sum+=v==126?252:v;
                return v;
            }
            int id=Decode(),addr=Decode();
            var data=new byte[n];
            for(int i=0;i<n;i++)data[i]=(byte)Decode();
            if(Decode(false)!=(sum&255))throw new InvalidDataException("AB9 checksum");
            if(id==(group|128)&&addr==33&&match(data))return data;
        }
    }
    internal static string Apply(Link port,Func<bool> stop){
        Read(port,9,new byte[0],b=>b.Length==2&&(b[0]!=0||b[1]!=0),stop);
        var fw=Read(port,4,new byte[]{0,0,0,0,165},b=>b.Length==4,stop);
        var version=new Version(fw[0],fw[1],fw[3],fw[2]);
        if(version<new Version(1,1,5,2)||fw[0]!=1)throw new InvalidDataException("Unsupported AB9 firmware "+version);
        int Value(byte key){
            bool small=key==Flight;
            var q=small||key==Game?new byte[]{key}:new byte[]{key,0,0};
            var b=Read(port,30,q,x=>x.Length==(small?2:3)&&x[0]==key,stop);
            int v=small?b[1]:256*b[1]+b[2];
            if(v>100)throw new InvalidDataException("Invalid AB9 value "+key.ToString("X2"));
            return v;
        }
        void VerifyMode(){
            if(Value(Flight)!=0)throw new InvalidOperationException("Switch to Flight Base mode in Pit House");
            int mode=Value(Feedback);
            if(mode!=1&&mode!=2)throw new InvalidOperationException("Enable DirectInput in MOZA Cockpit");
        }
        VerifyMode();
        int torque=Value(Torque),intensity=Value(Intensity),game=Value(Game);
        if(torque==0||intensity==0||game==0)throw new InvalidOperationException($"AB9 output disabled • torque {torque}% intensity {intensity}% game {game}%");
        var changes=new List<byte>();
        foreach(byte key in resistance)if(Value(key)!=0)changes.Add(key);
        void Write(byte key,int target){
            if(stop())throw new OperationCanceledException();
            port.Send(Packet(31,18,key,0,(byte)target));
            System.Threading.Thread.Sleep(20);
            if(Value(key)!=target)throw new InvalidDataException("AB9 readback mismatch "+key.ToString("X2"));
        }
        if(changes.Count>0){
            try{
                Write(Torque,0);
                foreach(byte key in changes)Write(key,0);
                VerifyMode();
                foreach(byte key in resistance)if(Value(key)!=0)throw new InvalidDataException("AB9 resistance changed");
                if(Value(Intensity)!=intensity||Value(Game)!=game||Value(Torque)!=0)
                    throw new InvalidDataException("AB9 output settings changed");
                Write(Torque,torque);
            }catch(Exception e){
                throw new InvalidOperationException("Check AB9 in Cockpit before retry. Torque may be zero or unconfirmed. "+e.Message);
            }
        }
        return $"AB9 {version} • base effects verified zero ({changes.Count} cleared) • torque {torque}% intensity {intensity}% game {game}%";
    }
#if !OFFLINE_TEST
    sealed class Serial : Link {
        internal SerialPort port;
        public void Send(byte[] bytes){port.DiscardInBuffer();port.Write(bytes,0,bytes.Length);}
        public int Next(){return port.ReadByte();}
    }
    internal static string Prepare(Func<bool> cancelled){
        var ports=new HashSet<string>(SerialPort.GetPortNames(),StringComparer.OrdinalIgnoreCase);
        string match=null;
        using(var usb=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB\VID_346E&PID_1000&MI_00")){
            if(usb!=null)foreach(var name in usb.GetSubKeyNames()){
                using(var key=usb.OpenSubKey(name))
                using(var p=key?.OpenSubKey("Device Parameters")){
                    var candidate=p?.GetValue("PortName") as string;
                    if(!string.Equals(key?.GetValue("Service") as string,"usbser",StringComparison.OrdinalIgnoreCase)
                       ||candidate==null||!ports.Contains(candidate))continue;
                    if(match!=null)throw new InvalidOperationException("Ambiguous AB9 configuration port");
                    match=candidate;
                }
            }
        }
        if(match==null)throw new InvalidOperationException("AB9 configuration port unavailable");
        using(var port=new SerialPort(match,115200){ReadTimeout=180,WriteTimeout=250}){
            port.Open();
            return Apply(new Serial{port=port},cancelled);
        }
    }
#endif
 }
}
