using ShiftLab;
using System;
using System.Linq;
using System.Collections.Generic;
sealed class BaseTests : BaseSetup.Link {
    readonly Dictionary<int,byte> regs=new Dictionary<int,byte>{{93,0},{133,1},{169,46},{174,69},{153,83},{175,100},{176,100},{177,10},{178,20}};
    readonly List<string> writes=new List<string>();
    Queue<byte> q;
    int skip=-1;
    bool bad,old;
    public int Next(){if(q.Count==0)throw new TimeoutException();return q.Dequeue();}
    public void Send(byte[] a){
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
            try{BaseSetup.Apply(a,()=>i==8&&a.writes.Count==2);}catch(Exception){failed=true;}
            test(failed&&a.writes.Count==(i<6?0:i==6?1:2)&&(i<7||a.regs[169]==0),"inhibit engagement • "+new[]{"old firmware","checksum","shifter mode","telemetry only","zero torque","invalid gain","mute rejected","spring readback failed","stop during setup"}[i]);
        }
    }
}
