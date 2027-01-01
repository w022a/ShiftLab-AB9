using System;
using System.Threading;
using ShiftLab;
static class ButtonTests {
 sealed class Port:IButtonPort{
    internal volatile int last=-1;
    internal int sends,zeros;
    internal volatile bool fail,closed;
    public void Send(int n){if(fail)throw new InvalidOperationException("disconnected");if(n==0)Interlocked.Increment(ref zeros);Interlocked.Increment(ref sends);last=n;}
    public void Dispose(){closed=true;}
 }
 public static void Run(Action<bool,string> test){
    var route=new ControllerRoute();
    int H(int time,int gear,bool neutral=false,bool shared=false,double speed=0,bool valid=false,bool flush=false,bool verified=false)=>
        route.Sample(time,false,gear,neutral,shared,speed,valid,15,flush,verified);
    for(int i=1;i<=7;i++){
        route=new ControllerRoute();
        test(H(0,i)==i,"initial gear without neutral "+i);
    }
    route=new ControllerRoute();
    test(H(0,-1)==8,"initial dedicated reverse");
    test(H(5,3)==3&&H(10,4)==4,"direct physical change without neutral sample");
    test(H(20,0)==4&&H(39,0)==4&&H(40,4)==4,"short detent dropout");
    test(H(50,0)==4&&H(70,0)==0&&H(75,4)==4,"release after 20 ms then reacquire without neutral");
    test(H(80,0)==4&&H(81,0,true)==0,"confirmed neutral bypasses tolerance");
    test(H(90,0,true)==0&&H(150,0,true)==0,"neutral has no button");
    test(H(160,3)==3&&H(180,3,valid:true)==3&&H(5000,3)==3,"third holds without game or speed");
    test(H(5200,3,flush:true,verified:true)==3,"verified same gear");
    test(H(5400,3,flush:true)==0&&H(5500,3)==0,"unverified timeout stays released");
    test(H(5600,0,true)==0&&H(5650,4)==4,"neutral clears fault");
    test(H(5900,5,flush:true,verified:true)==0,"changed gear during timeout");
    route=new ControllerRoute();
    test(H(0,-1,false,true)==0&&H(5,-1,false,true,double.NaN,true)==0,"shared slot needs speed");
    test(H(10,-1,false,true,70,true)==6,"first valid shared decision");
    test(H(30,-1,false,true,0,true)==6&&H(50,-1,false,true)==6,"shared sixth latched");
    test(H(300,-1,false,true,0,false,true,true)==6,"verified delay preserves sixth");
    test(H(310,0,true)==0&&H(320,-1,false,true,0,true)==8,"shared reverse");
    test(H(330,-1,false,true,60,true)==8,"shared reverse stays latched");
    route=new ControllerRoute();
    int Seq(int t,int g,bool neutral=false,bool flushed=false)=>route.Sample(t,true,g,neutral,false,0,false,0,flushed,false);
    test(Seq(0,0,true)==0&&Seq(10,1)==9&&Seq(39,1)==9&&Seq(40,1)==0,"pull pulse 30 ms");
    test(Seq(60,0)==0&&Seq(70,1)==0,"one pulse per sequential stroke");
    test(Seq(100,0,true)==0&&Seq(110,-1)==10,"push after reset");
    test(Seq(120,-1,false,true)==0&&Seq(200,-1)==0,"no sequential replay on driver flush");
    test(Seq(210,0,true)==0&&Seq(220,1)==9,"sequential rearmed");
    var port=new Port();
    bool Wait(Func<bool> f)=>SpinWait.SpinUntil(f,2000);
    using(var c=new ControllerOutput(()=>port)){
        test(Wait(()=>c.Ready)&&port.last==0,"opens in neutral");
        test(c.Set(4)&&Wait(()=>port.last==4)&&c.Set(0)&&Wait(()=>port.last==0),"fourth to neutral");
        test(c.Set(5)&&Wait(()=>port.last==5),"fifth down");
        int count=port.sends,zeroCount=port.zeros;
        for(int i=0;i<300;i++)c.Set(5);
        Thread.Sleep(1250);
        test(port.sends==count+1&&port.zeros==zeroCount,"held reports refresh without releasing");
        port.last=0;
        test(Wait(()=>port.last==5),"external clear corrected without a shift");
        c.Set(0);Wait(()=>port.last==0);
        count=port.sends;Thread.Sleep(1150);
        test(port.sends>count,"neutral refresh");
        port.last=1;
        test(Wait(()=>port.last==0),"neutral corrects stale button one");
        c.Set(9);Wait(()=>port.last==9);
        count=port.sends;Thread.Sleep(1150);
        test(port.sends==count,"no sequential refresh");
    }
    test(port.closed&&port.last==0,"disposal clears before close");
    var first=new Port();var replacement=new Port();int opens=0;
    using(var c=new ControllerOutput(()=>++opens==1?first:replacement)){
        test(Wait(()=>c.Ready)&&c.Set(4)&&Wait(()=>first.last==4),"initial port engaged");
        first.fail=true;c.Set(5);
        test(Wait(()=>first.closed)&&!c.Ready&&!c.Set(6),"failed write closes port");
        test(Wait(()=>c.Ready)&&replacement.last==0,"reconnect starts clear");
        test(c.Set(6)&&Wait(()=>replacement.last==6),"fresh sample restores current gear");
    }
    var second=new Port();opens=0;
    using(var c=new ControllerOutput(()=>++opens==1?throw new ControllerMissing():second)){
        test(Wait(()=>c.Missing)&&!c.Set(9),"absent controller can be installed");
        test(Wait(()=>c.Ready)&&!c.Missing&&!c.Set(9)&&second.last==0,"missed pulse not repeated");
        test(c.Set(0)&&c.Set(10)&&Wait(()=>second.last==10),"new stroke after reconnect");
    }
    opens=0;
    using(var c=new ControllerOutput(()=>{Interlocked.Increment(ref opens);throw new Exception("offline");})){
        test(Wait(()=>opens>0),"offline startup");
    }
    test(opens==1,"dispose stops retry");
 }
}
