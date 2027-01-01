using ShiftLab;
using System;
using System.Linq;
using System.Collections.Generic;
sealed class BaseTests : BaseSetup.Port {
    public string Name {get;set;}="COM5";
    public bool Connected {get;set;}=true;
    int closes,packets;
    public void Dispose(){closes++;Connected=false;}
    readonly Dictionary<int,byte> regs=new Dictionary<int,byte>{{93,0},{133,1},{169,46},{174,69},{153,83},{175,100},{176,100},{177,10},{178,20}};
    readonly List<string> writes=new List<string>();
    Queue<byte> q;
    int skip=-1;
    bool bad,old;
    byte[] broken;
    public int Next(){if(q.Count==0)throw new TimeoutException();return q.Dequeue();}
    public void Send(byte[] a){
        packets++;
        if(broken!=null){q=new Queue<byte>(broken);return;}
        byte id=a[2],key=a[4];
        void Reply(params byte[] data){
            byte[] b=BaseSetup.Packet((byte)(128+id),33,data);
            if(bad)b[b.Length-1]^=1;
            q=new Queue<byte>(b);
        }
        if(id==9)Reply(1,1);
        else if(id==4)Reply(1,1,2,(byte)(old?4:5));
        else if(id==31){
            if(key!=169&&regs[169]!=0)throw new Exception("write while powered");
            writes.Add(key+"="+a[6]);
            if(key!=skip)regs[key]=a[6];
        }else if(key==93)Reply(key,regs[key]);
        else Reply(key,0,regs[key]);
    }
    internal static void Run(Action<bool,string> test){
        int opens=0;string name="COM5";
        BaseTests current=null;
        var session=new BaseSetup.Session(()=>name,n=>{opens++;return current=new BaseTests{Name=n};},_=>{});
        session.Reserve();session.Reserve();
        test(opens==1&&current.packets==0&&current.closes==0&&session.Status=="COM5 reserved","startup and monitor share one silent COM reservation");
        session.Prepare(()=>false);
        int first=current.packets;
        session.Prepare(()=>false);
        test(opens==1&&first>0&&current.packets>first&&current.closes==0,"repeated starts verify on the held port");
        var oldPort=current;name="COM27";session.Reserve();
        test(oldPort.closes==1&&current.Name==name&&current.packets==0,"configuration port number changes are re-resolved");
        current.Connected=false;session.Reserve();
        test(opens==3&&current.Connected,"disconnected port replaced at next reservation");
        session.Dispose();session.Dispose();session.Reserve();
        test(opens==3&&current.closes==1,"plugin end releases once and late callback cannot reopen");
        int tries=0;
        using(var busy=new BaseSetup.Session(()=>name,n=>{
            if(++tries==1)throw new BaseSetup.PortBusy(n,new UnauthorizedAccessException());
            return current=new BaseTests{Name=n};
        },_=>{})){
            busy.Reserve();test(busy.Status=="COM27 busy","busy port is visible before force activation");busy.Prepare(()=>false);
            test(tries==2&&current.packets>0,"failed reservation does not prevent later verified start");
            current.bad=true;
            try{busy.Prepare(()=>false);throw new Exception("expected checksum failure");}
            catch(System.IO.InvalidDataException){}
            test(current.closes==1&&tries==2,"failed configuration closes lease without a second transaction");
        }
        foreach(var wire in new[]{new byte[]{126,2,126,1},new byte[]{126,65},new byte[]{126,2}}){
            int connections=0;
            using(var retry=new BaseSetup.Session(()=>name,n=>current=new BaseTests{
                Name=n,broken=++connections==1?wire:null},_=>{})){
                try{retry.Prepare(()=>false);throw new Exception("expected transport failure");}
                catch(Exception e) when(BaseSetup.Retryable(e)){
                    test(current.closes==1&&current.writes.Count==0,"released before retry: "+e.Message);
                }
                test(retry.Prepare(()=>false).Contains("46%")&&connections==2,"fresh setup verifies base after malformed or incomplete response");
            }
        }
        test(BaseSetup.Retryable(new System.IO.IOException())&&BaseSetup.Retryable(new Exception("new transport error"))&&
             !BaseSetup.Retryable(new OperationCanceledException()),"default transport retry, cancellation blocks");
        int attempts=0;
        try{BaseSetup.Open("COM5",()=>{attempts++;throw new UnauthorizedAccessException();});}
        catch(BaseSetup.PortBusy e){test(attempts==1&&e.Message.Contains("COM5"),"port access denied classified before any configuration");}
        test(BaseSetup.Contention(new System.IO.IOException("busy",unchecked((int)0x80070020)))&&
             !BaseSetup.Contention(new TimeoutException())&&!BaseSetup.Contention(new System.IO.IOException()),
             "port contention is labelled separately from other communication errors");
        test(BaseSetup.Packet(9,18).SequenceEqual(new byte[]{126,0,9,18,166}),"AB9 discovery wire bytes");
        test(BaseSetup.Packet(31,18,175,0,0).SequenceEqual(new byte[]{126,3,31,18,175,0,0,110}),"spring zero wire bytes");
        var a=new BaseTests();
        string msg=BaseSetup.Apply(a,()=>false);
        test(string.Join(",",a.writes)=="169=0,175=0,176=0,177=0,178=0,169=46"&&msg.Contains("46%")&&msg.Contains("69%")&&msg.Contains("83%"),"100% spring and damper, verified mute then four clears, original torque and gain limits");
        a.writes.Clear();a.regs[133]=2;BaseSetup.Apply(a,()=>false);
        test(a.writes.Count==0,"already clear and combined mode, no writes");
        for(int i=0;i<9;i++){
            a=new BaseTests();
            switch(i){
                case 0:a.old=true;break;
                case 1:a.bad=true;break;
                case 2:a.regs[93]=1;break;
                case 3:a.regs[133]=0;break;
                case 4:a.regs[169]=0;break;
                case 5:a.regs[153]=101;break;
                case 6:a.skip=169;break;
                case 7:a.skip=175;break;
            }
            bool failed=false;
            try{BaseSetup.Apply(a,()=>i==8&&a.writes.Count==2);}catch(Exception e){failed=true;test(BaseSetup.Retryable(e)==(i==1),"setup recovery policy "+i);}
            test(failed&&a.writes.Count==(i<6?0:i==6?1:2)&&(i<7||a.regs[169]==0),"inhibit engagement • "+new[]{"old firmware","checksum","shifter mode","telemetry only","zero torque","invalid gain","mute rejected","spring readback failed","stop during setup"}[i]);
        }
    }
}
