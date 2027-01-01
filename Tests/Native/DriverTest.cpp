// Offline integration harness. Uses the shipping SlStep and no real COM interfaces.
#define SIMULATE
#define SIMULATE_DRIVER
struct IDirectInputEffect;
#include "Core.h"
#include <cassert>
#include <iostream>
#ifndef _MSC_VER
#define __declspec(x)
#define __cdecl
#endif
#define CALLBACK
#define DIEDFL_INCLUDEHIDDEN 0x40000
#define FAILED(x) ((x)<0)
#define SUCCEEDED(x) ((x)>=0)
using ULONGLONG=unsigned long long;using HWND=int;using BOOL=int;
enum { S_OK=0, E_FAIL=-1,E_ABORT=-2,DIERR_OTHERAPPHASPRIO=-15,E_HANDLE=-11,E_INVALIDARG=-3,DI_DOWNLOADSKIPPED=2,
DIERR_UNSUPPORTED=-4,DIERR_DEVICEFULL=-5,DIERR_INVALIDPARAM=-6,DIERR_NOTEXCLUSIVEACQUIRED=-7,DIERR_NOTACQUIRED=-8,
DIERR_UNPLUGGED=-21,DIERR_NOTFOUND=-22,DIERR_INPUTLOST=-9,DIERR_NOTDOWNLOADED=-10, DIENUM_CONTINUE=1, DIEP_GAIN=4,DIEGES_PLAYING=1,DISFFC_STOPALL=1,DISFFC_RESET=2,
DIGFFS_DEVICELOST=1,DIGFFS_POWEROFF=2,DIGFFS_SAFETYSWITCHOFF=4,DIGFFS_USERFFSWITCHOFF=8,DIGFFS_ACTUATORSOFF=16,DIGFFS_PAUSED=32,DIGFFS_STOPPED=64,
DIRECTINPUT_VERSION=1,IID_IDirectInput8W,DI8DEVCLASS_GAMECTRL,DIEDFL_ATTACHEDONLY=1,DIEDFL_FORCEFEEDBACK=256,
DISCL_BACKGROUND,DISCL_EXCLUSIVE,DISCL_NONEXCLUSIVE,DIPH_DEVICE,DIPROPAUTOCENTER_OFF,DIPROP_AUTOCENTER,
GUID_Damper,GUID_Friction,GUID_Inertia,TIMERR_NOERROR=0 };
static int c_dfDIJoystick2;
static ULONGLONG ms=1000;
static long long fineUs=0;
static int delayStart,delayPoll,starts,closed,healthFlags,axisX=32767,axisY=32767,startResult;
static bool stoppedEffect,needsPoll=true;
static int polls,states,statusCalls;
static int acquireResult,resetResult,stopAllResult,unacquireResult,identity=7,reads,failRead,delayStatus;
ULONGLONG GetTickCount64(){return ms;}
int GetModuleHandleW(void*){return 0;}
int timeBeginPeriod(int){return 0;}void timeEndPeriod(int){}
void Sleep(int t){ms+=t;}
bool IsEqualGUID(int a,int b){return a==b;}bool IsWindow(int a){return a;}
struct DIDEVICEINSTANCEW{struct {unsigned Data1=0x1000346e;} guidProduct;const wchar_t *tszProductName=L"AB9",*tszInstanceName=L"test";int guidInstance=7;};
enum {DIDC_POLLEDDATAFORMAT=8,DIDC_HIDDEN=0x40000,DIPROP_VIDPID=888};
struct DIDEVCAPS{DWORD dwSize,dwFlags;};
struct DIJOYSTATE2{int lX=32767,lY=32767;};
struct DIPROPDWORD{struct Header{DWORD a,b,c,d;} diph;DWORD dwData;};
static int continuousStops=0;
struct IDirectInputEffect {
 DWORD duration=0;int startCount=0;
 bool playing=false;
 int setCount=0,stopFailure=0,statusFailure=0;
 long coeff=-1,sat=-1;
 DWORD lastGain=0,lastFlags=0,actualGain=0;
 int Start(int,int){++startCount;++starts;ms+=delayStart;delayStart=0;playing=true;return startResult;}
 int Stop(){if(duration==0xffffffffu)++continuousStops;playing=false;return stopFailure;}
 int SetParameters(DIEFFECT* d,DWORD f){if(d->cbTypeSpecificParams==sizeof(DICONDITION)*2){auto a=(DICONDITION*)d->lpvTypeSpecificParams;coeff=a->lPositiveCoefficient;sat=a->dwPositiveSaturation;}if(f&DIEP_GAIN)actualGain=d->dwGain;++setCount;lastGain=d->dwGain;lastFlags=f;return 0;}
 int GetEffectStatus(DWORD* s){++statusCalls;*s=playing&&!stoppedEffect;return statusFailure;}
 void Release(){delete this;}
};
static bool hiddenBase=true; static unsigned mockId=0x1000346e;
struct IDirectInputDevice8W{
 int Poll(){++polls;ms+=delayPoll;delayPoll=0;return 0;}
 int GetDeviceState(int,DIJOYSTATE2* s){++states;s->lX=axisX;s->lY=axisY;return 0;}
 int GetForceFeedbackState(DWORD* f){ms+=delayStatus;delayStatus=0;*f=(++reads==failRead)?0:healthFlags;return 0;}
 int CreateEffect(GUID,DIEFFECT* d,IDirectInputEffect** e,void*){*e=new IDirectInputEffect;(*e)->duration=d->dwDuration;(*e)->actualGain=d->dwGain;return 0;}
 int SetDataFormat(int*){return 0;}int SetCooperativeLevel(int,int){return 0;}
 int Acquire(){return acquireResult;}int Unacquire(){closed++;return unacquireResult;}
 int GetCapabilities(DIDEVCAPS* c){c->dwFlags=(hiddenBase?DIDC_HIDDEN:0)|(needsPoll?DIDC_POLLEDDATAFORMAT:0);return 0;}
 int GetProperty(int,DIPROPDWORD::Header* p){reinterpret_cast<DIPROPDWORD*>(p)->dwData=mockId;return 0;}
 int SetProperty(int,void*){return 0;}int SendForceFeedbackCommand(int c){return c==DISFFC_RESET?resetResult:stopAllResult;}
 void Release(){delete this;}
};
static bool noFFB=false,unplugged=false;
struct IDirectInput8W{
 int EnumDevices(int,BOOL (*cb)(const DIDEVICEINSTANCEW*,void*),void* context,int flags){assert(flags&DIEDFL_INCLUDEHIDDEN);if(unplugged||(noFFB&&(flags&DIEDFL_FORCEFEEDBACK)))return 0;DIDEVICEINSTANCEW d;d.guidProduct.Data1=mockId;d.guidInstance=identity;cb(&d,context);return 0;}
 int CreateDevice(int,IDirectInputDevice8W** p,void*){*p=new IDirectInputDevice8W;return 0;}
 void Release(){delete this;}
};
int DirectInput8Create(int,int,int,void** p,void*){*p=new IDirectInput8W;return 0;}
#include "Engine.cpp"
static void gainSweep(){
 for(int layout:{Core::SixR,SeqLayout}){
   bool seq=layout==SeqLayout;
   Options options{2,1,100,100,50,45,20,75,39,seq?0:100,6};
   options.layout=layout;options.retention=seq?0:50;options.damper=25;options.inertia=10;options.friction=15;
   options.depth=seq?86:100;
   Sample data{};
   resetResult=E_FAIL;assert(!SlOpen(1,&options)&&!dev);resetResult=0;
   assert(!SlOpen(1,&options,[](){return 0;})&&!dev);
   assert(SlOpen(1,&options)==1);
   for(int target:{1,100,1,50,100,5}){
      options.gain=target;
      int ticks=0;
      do{
         ms+=5;
         assert(SlStep(&options,100,0,0,0,20000,&data)==1);
         int count=0;
         for(auto& pair:core->output.effects)if(auto fx=pair.second.effect){
            assert(fx->actualGain==10000);
            if(effectBit(pair.first)>=128){
               assert(fx->duration==0xffffffffu && fx->startCount==1);
               assert(bool(fx->lastFlags&DIEP_NORESTART)==(seq||pair.first=="torqueSpring"));
            }else assert(fx->duration!=0xffffffffu);
            auto& e=pair.second;
            assert(e.sentPercent==data.gain);
            if(pair.first=="damper"){
               assert(fx->coeff==25*data.gain);
               assert(fx->sat==100*data.gain);
            }
            ++count;
         }
         assert(count==data.total&&count>=5);
         assert(++ticks<1100);
      }while(data.gain!=target);
      if(target==1)assert(ticks==1);
   }
   int prev=axisY;
   auto move=[&](int y){axisY=y;ms+=5;assert(SlStep(&options,100,0,0,0,20000,&data)==1);};
   move(32767);
   if(seq){
      move(45000);assert(data.ready&&!data.gear);
      options.depth=20;options.size=40;options.reset=85;
      move(45000);assert(data.geometryPending&&!data.gear&&opt.depth==86);
      move(32767);assert(!data.geometryPending&&!data.gear&&opt.depth==20&&opt.reset==85&&opt.size==40);
      move(45000);assert(data.gear==1);
      std::cout<<"PASS shortening throw mid-stroke emits no gear until new stroke after centre\n";
   }else{
      double old=core->pattern.neutralRadius();
      for(int width:{75,125}){
         options.gateWidth=width;move(32767);
         assert(std::abs(core->pattern.roundingFactorAsJoystick()-std::min(6553.5*width/100.,core->pattern.getSlotSpacingAsJoystick()*.45))<1e-6);
         assert(core->pattern.neutralRadius()==old&&data.neutral);
      }
      options.gateWidth=100;move(32767);assert(core->pattern.neutralRadius()==old&&data.neutral);
      options.manualChannel=1;options.channel=10;move(38000);assert(!data.neutral);
      options.channel=35;move(38000);assert(data.neutral);
      options.channel=20;options.manualChannel=0;move(32767);
      assert(core->pattern.neutralRadius()==old);
      std::cout<<"PASS live neutral adjustment and return to reference without re-engagement\n";
      std::cout<<"PASS live gate width and fixed reference neutral clearance\n";
   }
   for(int i=0;i<820;++i)move(32767);
   for(auto name:{"slotSpring","neutralSpring","detentSpring"}){
      auto fx=core->output.effects.at(name).effect;
      assert(fx->playing&&fx->startCount==1);
   }
   axisY=prev;
   int beforeStops=continuousStops;
   assert(SlClose()==1&&continuousStops==beforeStops+3);
   std::cout<<"PASS live "<<(seq?"sequential":"H-pattern")<<" gain 1/100/1/50/100/5 reaches all allocated channels via software scaling\n";
 }
 polls=states=starts=closed=statusCalls=reads=0;
}
int main(){
 {
   DIEFFECT d{}; DICONDITION c{9000,-10000,4000,6000,10000,99};
   d.cAxes=1;d.lpvTypeSpecificParams=&c;d.cbTypeSpecificParams=sizeof c;
   OutputFrame a(GUID_Spring,d,25),b(GUID_Spring,d,100);
   assert(a.axes[0].lPositiveCoefficient==-2500&&a.axes[0].lNegativeCoefficient==1000);
   assert(a.axes[0].dwPositiveSaturation==1500&&a.axes[0].dwNegativeSaturation==2500);
   assert(a.axes[0].lOffset==9000&&a.axes[0].lDeadBand==99&&b.axes[0].lPositiveCoefficient==-10000);
   DIPERIODIC wave{6000,0,10,20000};d.lpvTypeSpecificParams=&wave;d.cbTypeSpecificParams=sizeof wave;
   OutputFrame w(GUID_Triangle,d,25);assert(w.wave.dwMagnitude==1500&&w.wave.dwPeriod==20000);
   DICONSTANTFORCE f{-4000};d.lpvTypeSpecificParams=&f;d.cbTypeSpecificParams=sizeof f;
   assert(OutputFrame(GUID_ConstantForce,d,25).push.lMagnitude==-1000);
   std::cout<<"PASS scaled asymmetric spring, saturation, vibration and pushback preserve geometry and timing\n";
 }
 {
   assert(Startup::gain(1)==1&&Startup::gain(100)==3);
   Startup guide;guide.begin(32000,32567,32767,0);
   assert(guide.sample(32000,32567,10,100)==1&&guide.ty==32767);
   assert(guide.sample(32000,32767,14,100)==2&&guide.tx==32000);
   assert(guide.sample(32000,32767,18,100)==2&&guide.tx==32080);
   guide.begin(32767,32767,32767,0);
   assert(guide.sample(32767,32767,0,100)==3);
   for(int t=10;t<=400;t+=10)assert(guide.sample(32767,32767,t,100,-1,false)==3);
   assert(guide.sample(32767,32767,410,100)==0);
   std::cout<<"PASS fixed capped guide, 20 counts/ms, immediate waypoint, centred handover waits for support\n";
 }
 gainSweep();
 Options o{2,3,100,100,50,40,35,100,25,100,3};o.damper=20;o.friction=10;o.retention=50;
 IDirectInputDevice8W testDevice{};
 for(bool flag:{false,true}){
   hiddenBase=flag;
   assert(inspectBase(&testDevice)==int(flag));
   mockId=0x12345678;
   bool rejected=false;
   try{inspectBase(&testDevice);}catch(...){rejected=true;}
   assert(rejected);
   mockId=0x1000346e;
 }
 std::cout<<"PASS visible and hidden AB9 identity checks and rejection of mismatched hardware IDs\n";
 assert(SlAbi()==204 && SlCrossPercent()==SlotPattern::crossPercent);
 {Options f{2,5,100,100,50,30,15,75,39,100,5};assert(f.grindRpm==1800);for(int n:{599,600,1800,12000,12001}){f.grindRpm=n;assert(acceptable(f)==(n>=600 && n<=12000));}std::cout<<"PASS grind range guard and 30 Hz default\n";}
 try{fail("poll interval 150 ms");}catch(...){assert(SlRetryKind()==None);}
 try{fail("new wording",Interrupted);}catch(...){assert(SlRetryKind()==Interrupted);}
 std::cout<<"PASS retry decisions independent of diagnostic text\n";
 for(auto error:{DIERR_UNPLUGGED,DIERR_NOTFOUND}){code=error;assert(SlRetryKind()==2);}
 code=S_OK;std::cout<<"PASS physical disconnection classified separately from transient loss\n";
 Options monitor=o;monitor.mode=monitor.gain=0;noFFB=true;
 for(int scenario=0;scenario<3;scenario++){
    unplugged=scenario==1;mockId=scenario==2?0x1002346e:0x1000346e;
    assert(!SlOpen(1,&monitor)&&SlRetryKind()==Missing&&!dev&&!starts);
    assert((stage.find("AB9 input only")!=std::string::npos)==(scenario==0));
    assert(SlClose()==1);
 }
 noFFB=unplugged=false;mockId=0x1000346e;
 resetResult=E_FAIL;
 assert(SlOpen(1,&monitor,[](){assert(false);return 0;})==1);
 assert(SlClose()==1);resetResult=0;
 {
   auto guide=o;guide.assist=1;
   auto before=starts;
   assert(!SlOpen(1,&guide,[](){return -1;})&&havePin&&!dev&&starts==before);
   assert(SlClose()==1&&SlRetryKind()==Interrupted);
   assert(!SlResume(1,&guide,29000,[](){return -1;})&&SlClose()==1&&SlRetryKind()==Interrupted);
   assert(!SlResume(1,&guide,28000,[](){return 0;})&&SlClose()==1&&SlRetryKind()==None);
   assert(starts==before);
   acquireResult=E_FAIL;
   assert(!SlOpen(1,&guide)&&SlClose()==1&&SlRetryKind()==Interrupted);
   acquireResult=DIERR_UNSUPPORTED;
   assert(!SlOpen(1,&guide)&&SlClose()==1&&SlRetryKind()==None);
   acquireResult=0;
   unplugged=true;
   assert(!SlOpen(1,&guide)&&SlClose()==1&&SlRetryKind()==None);
   unplugged=false;
   assert(!SlOpen(1,&guide,[](){return -1;})&&SlClose()==1&&SlRetryKind()==Interrupted);
   unplugged=true;
   assert(!SlResume(1,&guide,27000)&&SlClose()==1&&SlRetryKind()==Missing);
   unplugged=false;
   noFFB=true;
   assert(!SlResume(1,&guide,26000)&&SlClose()==1&&SlRetryKind()==None);
   noFFB=false;
   std::cout<<"PASS bounded setup retries, driver rejection, absent vs pinned and input-only base, no force starts\n";
   auto saved=identity;identity++;
   assert(!SlResume(1,&guide,25000,[](){assert(false);return 1;}));assert(SlClose()==1&&SlRetryKind()==None);
   identity=saved;
   static int prepares=0;
   assert(SlResume(1,&guide,25000,[](){++prepares;return 1;})&&prepares==1&&startup.phase==Startup::Wait&&starts==before);
   assert(SlClose()==1);
   std::cout<<"PASS busy port starts nothing, rejects identity change and rechecks original before guide\n";
 }
 std::cout<<"PASS monitoring skips reset and onboard configuration\n";
 std::cout<<"PASS AB9 input only vs absent or different controller, no acquisition or motor start\n";
 {
   VibrationLimiter v;
   for(int span:{328,492,655,983,1311}){
     v={};
     assert(v.update(0,5,40000,5000)==5000);
     assert(v.update(5,5,40000+span,5000)==5000);
     assert(v.update(10,5,40000,5000)==5000);
     int allowed=span==328?5000:span==492?4250:span==655?3000:span==983?1250:0;
     assert(v.update(15,5,40000+span,5000)==allowed);
   }
   assert(v.update(300,5,41311,5000)==0);
   assert(v.update(315,5,41311,5000)==100);
   assert(v.update(330,0,2000,5000)==5000);
   for(int gear:{-1,1,5,6}){
     for(int sign:{1,-1}){
       v.update(0,0,30000,5000);
       int t=0;
       for(int d:{0,2000,4000,6000,3700,3700,3700,3700}){
         t+=5;assert(v.update(t,gear,30000+sign*d,5000)==5000);
       }
       assert(v.update(t+100,gear,30000+sign*6000,5000)==5000);
     }
   }
   std::cout<<"PASS alternating vibration curve, hold, neutral, reverse, entry and isolated rebound both directions\n";
 }
 Sample s{};
 int testPower=0;auto step=[&](){ms+=4;return SlStep(&o,100,0,0,testPower,20000,&s);};
 auto open=[&](){
   delayPoll=delayStart=healthFlags=startResult=0;stoppedEffect=false;axisY=32767;
   assert(SlOpen(1,&o)==1);assert(SlHidden()==1);assert(step()==1&&s.total==9);
   for(int i=0;i<24;i++)assert(step()==1);
 };
 needsPoll=false;polls=states=0;open();
 assert(!s.explicitPoll&&polls==0&&states>=28);
 for(auto& pair:core->output.effects)if(pair.second.effect){
    int b=effectBit(pair.first);assert(pair.second.params->dwDuration==(b>=128?0xffffffffu:b==1||b==2||b==4?1000000:2000000));
 }
 auto rpm=core->output.effects.at("engineVibration").effect;
 auto engine=[&](int power){ms+=5;assert(SlStep(&o,100,0,0,power,20000,&s)==1);};
 assert(!rpm->playing&&rpm->startCount==0);
 int begin=rpm->setCount;engine(20);engine(30);engine(40);engine(50);
 assert(s.buzz==20&&rpm->setCount==begin+1);
 engine(60);assert(s.buzz==60&&rpm->setCount==begin+2);
 engine(0);assert(s.buzz==0&&!rpm->playing&&rpm->startCount==1);
 for(int i=0;i<300;i++)engine(0);
 assert(!rpm->playing&&rpm->startCount==1);
 engine(60);assert(rpm->playing&&rpm->startCount==2&&rpm->setCount==begin+3);
 engine(0);assert(!rpm->playing);
 std::cout<<"PASS silent engine parked past expiry and immediate same-strength restart\n";
 assert(!polls);SlClose();
 std::cout<<"PASS state-only axes and RPM 20 ms coalescing, immediate silence and mixed expiry durations\n";
 {
   auto saved=o;
   int originalX=axisX;
   o.rpm=50;
   for(int pass=0;pass<3;pass++){
     axisX=axisY=32767;o.layout=SeqLayout;assert(SlOpen(1,&o)==1);assert(step()==1);
     auto move=[&](int dx,int dy,int gear,int expected){
       axisX=32767+dx;axisY=32767+dy;engine(5000);
       assert(s.gear==gear && (expected<0||s.buzz==expected));
     };
     move(0,0,0,5000);
     for(int sign:{-1,1}){
       move(0,sign*28000,sign,5000);
       move(0,0,0,5000);
       assert(s.ready);
     }
     // Same alternating X trace at rest, across strokes, or held forward.
     int y=pass==2?-28000:0;
     move(1500,pass==1?28000:y,pass==1?1:pass==2?-1:0,5000);
     move(0,y,pass==2?-1:0,5000);
     move(1500,pass==1?-28000:y,pass? -1:0,0);
     move(1500,0,0,0);
     assert(!core->output.effects.at("engineVibration").effect->playing);
     if(!pass)for(int i=0;i<510;i++)move(1500,0,0,i==509?5000:-1);
     assert(SlClose()==1);
     o.layout=13;axisX=32767;open();
     for(int dx:{0,1500,0,1500})move(dx,0,0,5000);
     assert(SlClose()==1);
   }
   axisX=originalX;o=saved;
   std::cout<<"PASS sequential full vibration on fore/aft strokes and centre rearm\n";
   std::cout<<"PASS lateral limiter at centre, across both shifts and held forward, then recovery\n";
   std::cout<<"PASS repeated sequential to H resets, H neutral unrestricted\n";
 }
 open();
 auto grindAt=[&](int y,int clutch){
    axisY=y;ms+=4;
    assert(SlStep(&o,clutch,0,0,0,20000,&s)==1);
 };
 for(int n=1;n<=2;n++){
    grindAt(32767,100);grindAt(49000,0);
    assert(s.grind&&s.rumble&&s.wall);
    for(auto name:{"rumble","rumblePushback"}){
       auto fx=core->output.effects.at(name).effect;
       assert(fx->playing&&fx->startCount==n);
    }
    grindAt(32767,100);
    for(auto name:{"rumble","rumblePushback"})assert(!core->output.effects.at(name).effect->playing);
 }
 SlClose();
 std::cout<<"PASS grind and pushback start together twice, stop immediately on release\n";
 needsPoll=true;polls=states=0;o.layout=13;open();assert(polls==states&&polls>0&&s.explicitPoll);
 auto shift=[&](int x,int y,int lock,int gear){
    axisX=x;axisY=y;ms+=5;
    assert(SlStep(&o,100,0,lock,0,20000,&s)==1);
    assert(s.gear==gear&&s.x==x&&s.y==y&&s.limit==lock&&s.total==9);
 };
 auto sent=[&](const char* name){
    auto& tx=core->output.effects.at(name).tx;
    DICONDITION a{};assert(tx.size>=sizeof a);std::memcpy(&a,tx.payload,sizeof a);return a;
 };
 shift(0,32767,0,0);shift(0,63000,0,2);
 shift(2184,63000,0,2);
 assert(sent("neutralSpring").lOffset==-10000&&sent("neutralSpring").lPositiveCoefficient==s.gain*100);
 assert(sent("slotSpring").lOffset==-10000&&sent("slotSpring").lPositiveCoefficient==s.gain*100);
 shift(2184,32767,0,0);
 assert(sent("neutralSpring").lOffset!=-10000);
 for(int x:{10922,32767})for(int dir:{-1,1}){
    shift(x,32767,0,0);
    int radius=o.channel*32767/100;
    for(int d:{-1,0,1,0,-1,1}){
       shift(x,32767+dir*(radius+d),0,0);
       auto support=sent("detentSpring");
       assert(support.lOffset==-joystickPositionToFFBOffset(axisY) && support.lDeadBand==o.zone*100 && !s.grind);
       assert(support.lPositiveCoefficient==-100*s.gain && support.lNegativeCoefficient==-100*s.gain);
       assert(support.dwPositiveSaturation==o.resistance*s.gain && support.dwNegativeSaturation==o.resistance*s.gain);
    }
 }
 std::cout<<"PASS gain-scaled edge output and reference ramp across four divider boundaries\n";
 shift(0,32767,0,0);shift(0,63000,0,2);
 for(int x:{8500,12000,21845,32767,0})shift(x,63000,0,2);
 shift(0,32767,0,0);
 for(int y:{22000,1000,32767,50000,64000,32767})shift(32767,y,0,0);
 std::cout<<"PASS SlStep holds second on lateral travel, divider blocks gear output in both directions\n";
 shift(21845,32767,1,0);shift(21845,65534,1,4);
 shift(32767,32767,1,0);shift(43690,0,1,5);
 // One tick per rebound, followed by a single neutral sample before sixth.
 shift(37000,2000,1,5);shift(44000,9000,1,5);shift(37000,9000,1,5);
 shift(43690,2000,1,5);shift(65535,32767,1,0);shift(65535,65534,1,0);shift(43690,32767,1,0);shift(43690,65534,1,6);
 std::cout<<"PASS SlStep retains 5 through lateral and depth rebound and accepts 6 after one neutral sample\n";
 shift(32767,32767,0,0);shift(43690,2000,0,5);
 for(int x:{51992,54613,65535,54613,43690})shift(x,2000,0,5);
 shift(43690,32767,0,0);shift(43690,65000,0,6);
 std::cout<<"PASS SlStep seated fifth through full sweep with lock off, raw X and normal 5 to 6\n";
 {
   o.rpm=50;axisX=43690;
   for(int i=0;i<160;i++){axisY=62000+2500*(i%2);engine(5000);assert(s.gear==6&&s.buzz==5000);}
   auto fx=core->output.effects.at("engineVibration").effect;
   for(int x:{44345,43690}){axisX=x;engine(5000);assert(s.buzz==5000);}
   axisX=44345;engine(5000);
   assert(s.buzz==3000&&core->lastMag==3000&&core->lastPeriod==20000&&fx->playing);
   for(int x:{42845,44345,42845}){axisX=x;engine(5000);}
   assert(s.buzz==0&&!fx->playing&&s.gear==6);
   for(int i=0;i<80;i++){axisX=43690+1600*(i%2);engine(5000);assert(!s.buzz&&!fx->playing);}
   for(int i=0;i<55;i++){engine(5000);assert(!s.buzz);}
   for(int i=0;i<440;i++){engine(5000);assert(s.buzz<=5000&&s.gear==6);}
   assert(s.buzz==5000&&fx->playing);
   int startsBefore=fx->startCount;
   for(int dir:{-1,1}){
     axisX=32767;axisY=32767;engine(5000);assert(!s.gear&&s.buzz==5000);
     axisX=43690;engine(5000);
     axisY=32767+dir*29000;
     for(int dx:{0,1200,2800,4500,2500,2100,2100,2100}){
       axisX=43690+dx;engine(5000);
       assert(s.gear==(dir<0?5:6)&&s.buzz==5000&&fx->playing&&fx->startCount==startsBefore);
     }
   }
   std::cout<<"PASS continuous engine playback through 6-neutral-5-neutral-6 with lateral slide and rebound\n";
   engine(0);assert(!s.buzz&&!fx->playing);o.rpm=3;
   std::cout<<"PASS pure Y travel, fast X cut, effect stop, sustained suppression, held offset and full restoration\n";
 }
 shift(32767,32767,0,0);shift(65535,32767,0,0);shift(65535,65534,0,-1);
 assert(SlClose()==1);
 for(int id:{12,13,ClassicFiveR}){
    axisX=axisY=32767;o.layout=id;open();
    int x=int(std::lround(core->pattern.slotPositionAsJoystick(core->pattern.slot_list[core->pattern.slot_list.size()-3])));
    shift(x,32767,1,0);
    int top=id==12?3:id==15?7:5;
    shift(65535,2000,1,id==ClassicFiveR?top:0);shift(x,32767,1,0);
    shift(65535,64000,1,0);
    shift(x,32767,0,0);shift(65535,32767,0,0);shift(65535,64000,0,-1);
    assert(SlClose()==1);
 }
 std::cout<<"PASS 4/5/6+R lock signals, gear results and raw axes through SlStep\n";
 o.layout=0;axisX=axisY=32767;
 std::cout<<"PASS SlStep 6+R high-speed 4 to 5 and 6, raw coordinates, unchanged channel count, reverse restored\n";
 StallGate held{true,100,32000,3000,3,0};
 assert(held.accept(300,32000,6072,3,0,9,9,true));
 assert(!held.accept(300,32000,6073,3,0,9,9,true));
 assert(!held.accept(300,32000,6000,3,0,9,9,false));
 assert(!held.accept(300,33025,6000,3,0,9,9,true));
 assert(!held.accept(300,32000,6000,4,0,9,9,true));
 assert(!held.accept(300,32000,6000,3,1,9,9,true));
 std::cout<<"PASS seated Y tolerance, strict lateral, gear, neutral and unseated checks\n";
 open();assert(SlClose()==1);int saved=starts;
 assert(SlReopen(1,&o)==0&&SlRetryKind()==0);SlClose();
 o.assist=1;identity=8;
 assert(SlReopen(1,&o)==0&&SlRetryKind()==0);SlClose();
 identity=7;
 for(int hr:{DIERR_INPUTLOST,DIERR_OTHERAPPHASPRIO,DIERR_NOTACQUIRED}){
    acquireResult=hr;assert(!SlReopen(1,&o));assert(SlClose()>0&&SlRetryKind()==4&&starts==saved);
 }
 acquireResult=0;assert(SlReopen(1,&o)==1&&starts==saved);
 std::cout<<"PASS unpowered busy reopen classified separately from loss during driving\n";
 assert(step()==1&&s.phase>0);assert(SlClose()==1);o.assist=0;
 std::cout<<"PASS same identity guided reopen, refusal of wrong identity or direct start\n";
 {
    auto original=o;
    o={2,5,90,85,50,35,20,60,45,100,40};o.layout=1;o.channel=35;o.size=35;o.assist=1;
    for(int scenario:{0,1,2,3,4}){
        healthFlags=DIGFFS_STOPPED;axisX=55000;axisY=29411;
        assert(SlOpen(1,&o)==1&&startup.goal==62258);
        int rc=1;
        for(int i=0;i<1200&&rc;i++){
            if(startup.phase==2&&scenario!=3)axisX=std::min(60207,axisX+40);
            if(scenario==2&&startup.phase==2)healthFlags=0;
            rc=step();
        }
        assert(!rc&&stage.find("guide stalled phase 2")==0&&SlClose()==4);
        if(scenario==2||scenario==3){assert(SlRetryKind()==0);continue;}
        assert(SlRetryKind()==5);
        int before=starts;
        assert(SlResume(1,&o,28000)==1);
        if(scenario==1)axisX=45000;
        for(int n=0;n<60;n++)assert(step()==1&&s.phase==4&&starts==before);
        rc=1;
        for(int n=0;n<1100&&rc;++n){
            if(scenario==0&&startup.phase==2)axisX=std::min(62258,axisX+40);
            rc=step();
            if(rc&&s.phase==0)break;
        }
        if(scenario==0){assert(rc&&s.phase==0&&SlClose()==1);}
        else {assert(!rc&&SlRetryKind()==0&&SlClose()==4);if(scenario==1)assert(before==starts);}
    }
    o=original;healthFlags=0;axisX=axisY=32767;
    std::cout<<"PASS R+4 60207/29411 replay, retry after double stop proof, movement, missing proof, no progress and repeated stall guards\n";
 }
 {
    open();report=0;assert(step()==1);
    auto baseline=reads;
    healthFlags=DIGFFS_ACTUATORSOFF;
    for(int i=0;i<249;i++)assert(step()==1&&reads==baseline);
    assert(step()==0&&reads==baseline+1&&SlRetryKind()==0);
    SlClose();healthFlags=0;
    std::cout<<"PASS status-only actuator fault detected at next 1000 ms check, no automatic restart\n";
 }
 int beforeStartup=statusCalls;
 open();for(int i=0;i<250;i++)assert(step()==1);
 assert(statusCalls-beforeStartup==6&&s.playing==6);
 std::cout<<"PASS one staggered startup read per effect\n";
 int base=starts;
 int priorChecks=statusCalls,priorReads=reads;
 for(int i=0;i<1000;i++){
    int n=statusCalls,r=starts;assert(step()==1);
    assert(statusCalls==n&&starts-r<=1);
 }
 assert(starts-base==12&&statusCalls==priorChecks&&reads-priorReads==4);
 assert(s.playing==6&&s.checkRate==1);
 std::cout<<"PASS zero steady-state effect checks and "<<reads-priorReads<<" device checks in 4 seconds, no routine effect batches\n";
 std::cout<<"PASS 9 allocated channels, 12 passive renewal starts in 4000 simulated ms\n";
 for(auto name:{"slotSpring","neutralSpring","detentSpring"}){
    auto fx=core->output.effects.at(name).effect;
    assert(fx->playing&&fx->duration==0xffffffffu&&fx->startCount==1);
 }
 int stopsBefore=continuousStops;
 assert(SlClose()==1&&continuousStops==stopsBefore+3);
 std::cout<<"PASS all three H springs started once and explicitly stopped\n";
 for(int gap:{141,249,250,297,499,500,550,600,700,800,900,1000}){
   o.gain=12;open();for(int j=0;j<260;j++)assert(step()==1);
   assert(s.gain==12);
   int before=closed;
   ms+=gap-4;
   if(gap==1000){assert(step()==0);SlClose();continue;}
   assert(step()==2&&gate.interval);
   assert(SlStep(&o,100,0,0,0,20000,&s)==1&&closed==before);
   assert(s.refreshes==(gap>=250)&&s.gain==(gap>=500?3:12));
   SlClose();
 }
 o.gain=3;
 for(int reason=0;reason<4;reason++){
   open();ms+=137;assert(step()==2);
   if(reason==0)axisY-=6000;
   if(reason==1)stoppedEffect=true;
   if(reason==2)healthFlags=DIGFFS_DEVICELOST;
   if(reason==3)core->output.effects.at("slotSpring").tx.expires=ms+10;
   assert(step()==0);SlClose();
 }
 std::cout<<"PASS interval 141/249/250/297/499/500/550/600/700/800/900/1000 ms, movement, playback loss, device loss and expiry\n";
 // Drive the actual passive wait before exercising powered guide edge cases.
 { Startup probe;probe.prepare(0,0,32767,0);
   assert(!probe.rested(0,0,249,false) && probe.rested(0,0,250,false));
   assert(!probe.rested(251,0,251,false) && !probe.rested(251,0,500,false) && probe.rested(251,0,501,false));
   assert(!probe.rested(251,0,502,true) && !probe.rested(251,0,751,false) && probe.rested(251,0,752,false));
   std::cout<<"PASS 249/250 ms boundary after rest, movement and interrupted observations\n"; }
 auto waitForGuide=[&](Options& cfg){
   int initial=starts;
   for(int n=1;n<=63;n++){
     ms+=4;
     assert(SlStep(&cfg,100,0,0,0,20000,&s)==1);
     if(n<63)assert(s.phase==4&&!active&&starts==initial);
   }
   assert(active&&s.phase!=4&&starts>initial);
 };
 open();SlClose();o.assist=1;
 {
   const auto savedOptions=o;const int sx=axisX,sy=axisY;
   for(int target:{SeqLayout,13})for(int phase:{1,2,3}){
      o.layout=target;o.gain=30;axisX=12000;axisY=9000;
      assert(SlOpen(1,&o)==1);waitForGuide(o);
      for(int i=0;i<2000;i++){
         axisX=startup.tx;axisY=startup.ty;
         assert(step()==1);if(s.phase==phase)break;
      }
      assert(s.phase==phase&&assist);
      for(int i=0;i<10;i++){axisX=startup.tx;axisY=startup.ty;assert(step()==1);}
      int tx=startup.tx,ty=startup.ty,prior=closed;
      ms+=136;assert(step()==2&&guidePending);
      assert(step()==1&&!guidePending&&closed==prior&&s.phase==phase);
      assert(startup.tx==tx&&startup.ty==ty);
      if(phase==3)assert(startup.stable==(long long)ms);
      for(int i=0;i<3000&&s.phase;i++){axisX=startup.tx;axisY=startup.ty;assert(step()==1);}
      assert(!s.phase&&SlClose()==1);
   }
   // Adjacent samples around the renewal boundary in the two failed starts.
   for(int age:{0,40,76}){
      axisX=32767;axisY=9000;
      assert(SlOpen(1,&o)==1);waitForGuide(o);
      for(int i=0;i<age/4;i++)assert(step()==1);
      int baseClose=closed;
      ms+=136;assert(step()==2&&step()==1&&closed==baseClose);
      assert(SlClose()==1);
   }
   axisX=axisY=32767;
   assert(SlOpen(1,&o)==1);waitForGuide(o);
   ms+=296;assert(step()==2&&step()==0);
   assert(SlClose()==1&&SlRetryKind()==3);
   int baseCount=starts;
   assert(SlResume(1,&o,28000)==1);
   for(int i=0;i<62;i++)assert(step()==1&&s.phase==4&&starts==baseCount);
   for(int i=0;i<1000&&s.phase;i++){axisX=startup.tx;axisY=startup.ty;assert(step()==1);}
   assert(!s.phase&&starts>baseCount&&SlClose()==1);
   std::cout<<"PASS 140 ms at guide ages 0/40/76 ms and 300 ms expired guide followed by verified same-base restart\n";
   for(int reason:{0,1,2,3,4,5,6}){
     axisX=32767;axisY=9000;assert(SlOpen(1,&o)==1);waitForGuide(o);
     ms+=reason==0?497:reason==1?496:136;
     if(reason!=0)assert(step()==2);
     if(reason==2)stoppedEffect=true;
     if(reason==3)healthFlags=DIGFFS_SAFETYSWITCHOFF;
     if(reason==4)axisX+=6000;
     if(reason==5)o.gain++;
     if(reason==6)ms+=120;
     assert(step()==0);
     assert(SlRetryKind()==((reason==3||reason==4)?0:3));
     SlClose();stoppedEffect=false;healthFlags=0;
   }
   assert(SlReopen(1,&o)==1);
   for(int i=0;i<60;i++)assert(step()==1&&s.phase==4);
   int quiet=starts;ms+=492;assert(step()==2&&step()==1&&s.phase==4);
   for(int i=0;i<62;i++)assert(step()==1&&s.phase==4);
   assert(starts==quiet&&step()==1&&s.phase!=4);SlClose();
   o=savedOptions;axisX=sx;axisY=sy;
   std::cout<<"PASS 140 ms startup gap in both layouts and all guide phases, dwell, no catch-up, expiry, actuator and deviation interlocks, passive stability reset\n";
 }
 {
   const int x0=axisX,y0=axisY;
   // Community report before and after force onset, same displacement and interval.
   fineUs=0;axisX=32767;axisY=30000;
   assert(SlOpen(1,&o)==1);
   int baseline=starts;
   axisX-=2303;axisY+=706;ms+=23;fineUs=483;
   assert(SlStep(&o,100,0,0,0,20000,&s)==1&&s.phase==4&&starts==baseline);
   waitForGuide(o);
   assert(startup.origin==axisX&&startup.ty==axisY);
   axisX-=2303;axisY+=706;ms+=23;fineUs+=483;
   assert(!SlStep(&o,100,0,0,0,20000,&s));
   assert(stage.find("guide overspeed dx -2303 dy 706 in 23483 us limit 2191 phase 1")!=std::string::npos);
   assert(SlClose()==4&&SlRetryKind()==0);
   std::cout<<"PASS passive motion restarts dwell, powered overspeed releases: "<<stage<<"\n";
   for(int elapsed:{0,309,310,1000,5000}){
     fineUs=0;axisX=x0;axisY=y0;
     assert(SlOpen(1,&o)==1);waitForGuide(o);
     axisX+=207;axisY+=917;fineUs=elapsed;
     int rc=SlStep(&o,100,0,0,0,20000,&s);
     if(elapsed<310)assert(rc==0&&stage.find("guide overspeed")!=std::string::npos);
     else assert(rc==1);
     SlClose();
   }
   fineUs=0;axisX=x0;axisY=y0;
   // Deterministic counter transfer. This does not emulate wall-clock USB timing.
   stepDiUs=6500;priorDiUs=120;
   int prev=0;
   assert(SlStepDiUs(&prev)==6500&&prev==120);
   assert(SlStepDiUs(&prev)==6500&&prev==120);
   std::cout<<"PASS step diagnostics expose both counters without resetting them\n";
   std::cout<<"PASS 207/917 replay same coarse tick, 0/309 us trip, 310/1000/5000 us accepted\n";
 }
 o.assist=0;open();SlClose();o.assist=1;
 assert(SlReopen(1,&o)==1);int baseStarts=starts;
 for(int i=0;i<122;i++){
   if(i==60)axisY+=3500;
   assert(step()==1&&s.phase==4&&starts==baseStarts);
 }
 for(int i=0;i<18;i++)assert(step()==1);
 assert(s.phase!=4&&starts>baseStarts);
 axisY-=4500;assert(step()==0&&stage.find("guide overspeed")!=std::string::npos);
 SlClose();o.assist=0;
 std::cout<<"PASS motion resets quiet window, no early Start, fresh guide reference and overspeed trip\n";
 {
   assert(SlOpen(1,&o)==1&&step()==1);
   assert(SlPauseLayout()==1);
   auto swap=o;swap.assist=1;
   healthFlags=DIGFFS_DEVICELOST;
   assert(!SlChangeLayout(&swap)&&!core&&!active);
   healthFlags=0;assert(SlClose()==1&&!dev);
   assert(SlOpen(1,&o)==1&&step()==1);
   core->output.effects.at("detentSpring").effect->stopFailure=DIERR_NOTEXCLUSIVEACQUIRED;
   assert(!SlPauseLayout()&&!SlChangeLayout(&swap));
   assert(SlClose()==2&&!dev);
   healthFlags=DIGFFS_STOPPED;
   assert(SlRecover(1)==1);
   healthFlags=0;
   std::cout<<"PASS lost device or uncertain stop prevents retained restart\n";
 }
 for(int target:{SeqLayout,13}){
   o.layout=target==SeqLayout?13:SeqLayout;
   static int checks=0;
   int before=checks;
   assert(SlOpen(1,&o,[](){++checks;return 1;})==1&&step()==1&&s.phase==0);
   int releases=closed;
   auto original=dev;
   assert(!SlChangeLayout(&o));
   assert(SlPauseLayout()==1&&!core&&!active&&dev==original&&closed==releases);
   o.layout=target;o.assist=1;o.gain=100;
   acquireResult=DIERR_OTHERAPPHASPRIO;
   assert(SlChangeLayout(&o)==1&&checks==before+1&&closed==releases&&dev==original);
   acquireResult=0;
   assert(!SlPauseLayout()&&!SlChangeLayout(&o));
   int baseline=starts;
   for(int i=0;i<15;i++){
     axisY+=160; // continued movement just after releasing the old layout
     assert(step()==1&&s.phase==4&&starts==baseline);
   }
   for(int i=0;i<61;i++)assert(step()==1&&s.phase==4&&starts==baseline);
   for(int i=0;i<3;i++)assert(step()==1);
   assert(s.phase==1&&starts>baseline&&startup.watchY==axisY);
   int overlap=0;
   for(int i=0;i<3000&&s.phase;i++){
     axisY=startup.ty;axisX=startup.tx;
     assert(step()==1);
     if(s.phase==3){
        ++overlap;
        for(const auto& axis:passive[3].axes)
           assert(axis.lPositiveCoefficient==10000&&axis.lNegativeCoefficient==10000);
        assert(passive[3].desc.dwGain<=300);
        assert(assist&&assist->playing&&s.gear==0);
        for(auto& kv:core->output.effects)if(auto e=kv.second.effect)
           assert(e->playing==(kv.first=="slotSpring"||kv.first=="neutralSpring"||kv.first=="damper"));
     }
   }
   assert(overlap>=122&&overlap<=125&&s.phase==0&&s.gain==100&&!assist);
   assert(core->output.effects.at("slotSpring").effect->playing&&core->output.effects.at("neutralSpring").effect->playing);
   assert(core->output.effects.at("detentSpring").sentPercent==3);
   for(int tick=1;tick<=125;tick++){
      assert(core->output.effects.at("detentSpring").sentPercent==std::min(100,3+(tick-1)*4/5));
      assert(step()==1&&s.gain==std::min(100,3+(overlap*4+tick*4)/5));
   }
   o.gain=5;assert(step()==1&&s.gain==5);
   o.gain=100;assert(step()==1&&s.gain==5);
   o.gain=3;
   assert(SlClose()==1);
   std::cout<<"PASS continuous support through the 400 ms settle and normal live gain in layout "<<target<<"\n";
   std::cout<<"PASS settled assisted switch into layout "<<target<<" through full pattern\n";
   o.assist=0;axisX=axisY=32767;
 }
 {
   o.layout=SeqLayout;o.assist=1;o.gain=5;axisX=32767-80;axisY=32767;
   assert(SlOpen(1,&o)==1);waitForGuide(o);
   assert(assist&&assist->playing&&s.phase==2);
   startResult=E_FAIL;assert(step()==0&&!dev&&!assist&&stage.find("start ")==0);
   startResult=0;SlClose();
   std::cout<<"PASS failed support start releases guide and aborts before engagement\n";
 }
 // Replay a lever settling just inside either threshold, then drifting across it.
 for(int layout:{Core::SixR,SeqLayout})for(int sign:{-1,1})for(bool lateral:{false,true}){
   Options test=o;test.layout=layout;test.assist=1;test.gain=50;test.depth=100;test.reset=50;
   int home=layout==SeqLayout?32767:Core(test).homeX();
   axisX=home+(lateral?sign*2000:0);
   axisY=32767+(lateral?0:sign*windowY(test));
   assert(SlOpen(1,&test)==1);waitForGuide(test);
   auto guideStep=[&](){ms+=4;return SlStep(&test,100,0,0,0,20000,&s);};
   for(int n=0;n<250&&startup.phase!=3;n++)assert(guideStep()==1);
   assert(assist&&s.phase==3);
   int& axis=lateral?axisX:axisY;
   for(int offset:{1,100,1}){
      for(int n=0;n<45;n++)assert(guideStep()==1&&s.phase==3);
      axis+=sign*offset;
      assert(guideStep()==1&&s.phase==3&&s.gear==0&&startup.stable==-1);
      for(auto name:{"slotSpring","neutralSpring"})assert(core->output.effects.at(name).effect->playing);
      assert(assist->playing&&startup.stable==-1);
      axis-=sign*offset;
   }
   for(int n=0;n<100;n++)assert(guideStep()==1&&s.phase==3&&s.gear==0);
   assert(guideStep()==1&&s.phase==0&&s.gear==0&&!assist);
   assert(SlClose()==1);
   std::cout<<"PASS edge replay layout "<<layout<<" "<<(lateral?"X":"Y")<<" direction "<<sign<<" full resettle with support\n";
 }
 // A recorded 4477-count excursion can recover only after returning inside.
 for(bool recover:{false,true}){
   Options test=o;test.layout=Core::SixR;test.assist=1;test.gain=100;test.channel=38;test.longitudinal=15;
   axisX=22441;axisY=29225;
   assert(SlOpen(1,&test)==1);waitForGuide(test);
   auto tick=[&](){ms+=4;return SlStep(&test,100,0,0,0,20000,&s);};
   for(int i=0;i<400&&startup.phase!=3;i++)assert(tick()==1);
   assert(s.phase==3&&startup.goal==21845);
   for(int i=0;i<90;i++)assert(tick()==1&&s.phase==3);
   axisY=28290;
   for(int i=0;i<80;i++){
      assert(tick()==1&&s.phase==3&&startup.stable==-1&&s.gear==0);
      assert(assist&&assist->playing&&passive[3].axes[1].lPositiveCoefficient==10000);
   }
   if(recover){
      axisY=29225;
      for(int i=0;i<100;i++)assert(tick()==1&&s.phase==3&&s.gear==0);
      for(int i=0;i<20&&s.phase;i++)assert(tick()==1);
      assert(!s.phase&&!assist&&s.gain==100&&s.gear==0);
      std::cout<<"PASS 22441/28290 transient waits for full resettle with guide held\n";
   }else{
      int rc=1;for(int i=0;i<700&&rc;i++)rc=tick();
      assert(!rc&&guideAbort&&!dev&&!assist&&stage.find("guide settling timeout xy 22441,28290")!=std::string::npos);
      std::cout<<"PASS 22441/28290 sustained drift still stalls safely\n";
   }
   SlClose();
 }
 for(auto point:{std::pair<int,int>{21297,28024},{21277,28066}}){
   Options test=o;test.layout=Core::SixR;test.assist=1;test.gain=100;test.channel=38;
   axisX=point.first;axisY=32767;
   assert(SlOpen(1,&test)==1);waitForGuide(test);
   auto tick=[&](){ms+=4;return SlStep(&test,100,0,0,0,20000,&s);};
   for(int i=0;i<250&&startup.phase!=3;i++)assert(tick()==1);
   assert(s.phase==3&&startup.goal==21845);
   while(axisY>28067){axisY=std::max(28067,axisY-100);assert(tick()==1&&s.phase==3);}
   axisY=point.second;
   assert(!tick()&&guideAbort&&!dev&&!assist&&stage.find("left neutral channel phase 3")!=std::string::npos);
   std::cout<<"PASS observed boundary abort "<<stage<<"\n";
   SlClose();
 }
 for(int drift:{301,1}){
   axisX=34767;axisY=32767;o.layout=SeqLayout;o.assist=1;
   assert(SlOpen(1,&o)==1);waitForGuide(o);
   for(int n=0;n<200&&startup.phase!=3;n++)assert(step()==1);
   assert(assist&&s.phase==3);axisX+=drift;
   int rc=1;for(int n=0;n<700&&rc;n++)rc=step();
   assert(!rc&&guideAbort&&!dev&&!assist&&SlRetryKind()==0);
   assert(stage.find(drift==301?"lever left centre":"guide settling timeout")!=std::string::npos);
   assert(SlClose()==4);
 }
 std::cout<<"PASS excess handover drift and sustained out-of-window position abort\n";
 for(int scenario:{0,1,2,3}){
   o.layout=SeqLayout;o.assist=1;o.gain=5;axisX=axisY=32767;
   assert(SlOpen(1,&o)==1);waitForGuide(o);
   for(int n=0;n<100&&startup.phase!=3;n++)assert(step()==1);
   assert(s.phase==3&&assist);
   if(scenario==0){for(int k=0;k<18;k++){axisX+=100;assert(step()==1);} axisX+=100;}
   if(scenario==1)core->output.effects.at("neutralSpring").effect->statusFailure=E_FAIL;
   if(scenario==2)stoppedEffect=true;
   if(scenario==3){assert(SlClose()==1&&!assist&&!dev);continue;}
   int rc=1;for(int n=0;n<120&&rc;n++)rc=step();
   assert(!rc&&!dev&&!assist&&guideAbort&&SlRetryKind()==0);

   assert(stage.find(scenario?"handover spring unavailable":"guide deviated")!=std::string::npos);
   stoppedEffect=false;SlClose();
 }
 std::cout<<"PASS handover rejects drift, status error and silent spring, accepts explicit Stop\n";
 o.gain=3;o.assist=0;axisX=axisY=32767;
 o.layout=0;open();assert(SlClose()==1);o.assist=1;
 assert(SlResume(1,&o,200)==1);int quietStarts=starts;
 for(int i=0;i<100&&dev;i++){int rc=step();assert(!rc||s.phase==4);}
 assert(!dev&&stage.find("recovery window elapsed")==0&&starts==quietStarts);SlClose();
 for(bool automatic:{false,true}){
   for(int scenario:{0,1,2}){
     axisY=32767;
     assert((automatic?SlResume(1,&o,28000):SlReopen(1,&o))==1);
     quietStarts=starts;
     auto deadline=recoveryEnd;
     for(int i=0;i<3000;i++){
       axisY=32767+400*(i%2);
       assert(step()==1&&s.phase==4&&starts==quietStarts&&recoveryEnd==deadline);
     }
     if(scenario==0){
       for(int i=0;i<62;i++)assert(step()==1&&s.phase==4&&starts==quietStarts);
       assert(step()==1&&s.phase!=4&&starts>quietStarts);
     }else if(scenario==1){
       for(int i=0;i<5000&&dev;i++){
         axisY=32767+400*(i%2);
         int result=step();assert(!result||s.phase==4);
       }
       assert(!dev&&starts==quietStarts&&stage.find("recovery window elapsed")==0);
       assert(stage.find("peak axis delta 400")!=std::string::npos&&SlRetryKind()==0);
     }else assert(starts==quietStarts);
     SlClose();assert(!dev&&!assist);
   }
   std::cout<<"PASS "<<(automatic?"automatic recovery":"layout switch")<<" passive 12s then 250ms quiet, deadline and cancellation\n";
 }
 o.assist=0;
 open();assert(SlClose()==1);o.assist=1;axisY=30000;
 assert(SlOpen(1,&o)==1);waitForGuide(o);assert(s.phase==1);
 assert(assist&&assist->actualGain==300&&assist->coeff==10000&&assist->sat==10000);
 std::cout<<"PASS fixed guide spring and capped DirectInput gain\n";
 int rcGuide=1;
 for(int i=0;i<30&&rcGuide==1;i++){axisY-=100;rcGuide=step();}
 assert(rcGuide==0&&stage.find("moving away from goal")!=std::string::npos);
 SlClose();o.assist=0;
 std::cout<<"PASS ordinary engage waits for stillness and reports guide deviation reason\n";
 for(int master:{1,100}){
   o.assist=1;o.gain=master;axisX=32767;axisY=9000;
   assert(SlOpen(1,&o)==1);waitForGuide(o);
   for(int k=0;k<200;k++)assert(step()==1);
   assert(assist&&assist->coeff==10000&&assist->sat==10000&&assist->actualGain==DWORD(std::min(master,3)*100)&&startup.ty==13000);
   int rc=1;for(int k=0;k<500&&rc==1;k++)rc=step();
   assert(rc==0&&stage.find("guide stalled phase 1 xy 32767,9000 target 32767,13000 requested gain "+std::to_string(std::min(master,3))+"%")!=std::string::npos);
   assert(SlClose()==4);
   std::cout<<"PASS stationary guide at gain "<<master<<" caps and aborts with position diagnostics\n";
 }
 o.assist=0;o.gain=3;axisX=axisY=32767;
 testPower=100;
 for(int test=0;test<9;test++){
   open();core->output.effects.at("engineVibration").tx.due=ms;int before=closed;int count=starts;
   if(test==8)startResult=DIERR_INPUTLOST;
   delayStart=test==6?1000:531;
   int result=step();
   if(test==8)assert(SlRetryKind()==1);
   if(test>=6&&test!=7){assert(result==0&&closed==before+1);SlClose();continue;}
   assert(result==2&&starts==count+1&&closed==before);
   switch(test){
     case 1:axisY+=5000;break;
     case 2:stoppedEffect=true;break;
     case 3:healthFlags=DIGFFS_DEVICELOST;break;
     case 4:delayPoll=90;break;
     case 5:ms+=450;break; // 531 + 450 + 4 ms enters active wave expiry guard
     case 7:assert(SlClose()==1&&closed==before+1);continue;
   }
   int next=step();
   if(test==3)assert(SlRetryKind()==0);
   if(test==5)assert(stage.find("expired or near expiry engineVibration")==0);
   if(test==1||test==2)assert(SlRetryKind()==3);
   if(!test){assert(next==1&&closed==before&&s.playing==7);for(int i=0;i<500;i++)assert(step()==1);}
   else assert(next==0&&closed==before+1);
   SlClose();
 }
 std::cout<<"PASS 531 ms recovery without unacquiring, abort on movement, lost playback, device loss, repeated delay, expiry, 1000 ms, STOP and lost access\n";

 testPower=0;
 // Same low gain and unchanged payloads: all active channels must bypass the cache.
 open();
 for(auto& pair:core->output.effects)if(auto e=pair.second.effect)e->setCount=0;
 int callDuration=0;
 delayPoll=533;assert(step()==2);
 assert(SlStepPeak(&callDuration)==1&&callDuration==533000);
 assert(step()==1&&s.refreshes==1);
 SlStepPeak(&callDuration);assert(callDuration==0);
 for(auto& pair:core->output.effects)if(auto e=pair.second.effect){
    if(pair.second.tx.idle){assert(e->setCount==0);continue;}
    assert(e->setCount==1 && (e->lastFlags&DIEP_GAIN) && (e->lastFlags&DIEP_TYPESPECIFICPARAMS));
 }
 assert(step()==1&&core->output.effects.at("slotSpring").effect->setCount==1);
 SlClose();
 o.gain=12;open();for(int i=0;i<260;i++)assert(step()==1);
 assert(s.gain==12);
 report=0;delayStatus=533;healthFlags=DIGFFS_STOPPED;
 assert(step()==2&&delayed=="status 533 ms");
 assert(SlStepPeak(&callDuration)==5&&callDuration==533000);
 std::cout<<"PASS per-step peak distinguishes injected Poll and device status delays and resets on next tick\n";
 assert(s.playing==6&&s.flags==DIGFFS_STOPPED);
 int beforeRecheck=statusCalls;assert(step()==1&&s.gain==3&&s.refreshes==1);assert(statusCalls-beforeRecheck==6);
 for(auto& pair:core->output.effects)if(auto e=pair.second.effect)if(!pair.second.tx.idle)assert(e->lastGain==10000);
 for(int i=0;i<150;i++)assert(step()==1);
 assert(s.gain==12);o.gain=3;
 core->output.effects.at("neutralSpring").effect->statusFailure=E_HANDLE;
 core->output.effects.at("detentSpring").effect->playing=false;
 health();assert(sample.statusError==256&&sample.missing==512);
 SlClose();
 std::cout<<"PASS 533 ms stall, six active writes, gain capped at 3%, ramp restoration, cache and per-effect diagnostics\n";
 testPower=100;
 auto invalid=[&](){
    open();core->output.effects.at("detentSpring").effect->stopFailure=E_HANDLE;
    core->output.effects.at("engineVibration").tx.due=ms;startResult=E_HANDLE;assert(step()==0);assert(SlClose()==2);
    assert(uncertain&&ownership&&!hardFailure);
 };
 invalid();int old=starts;healthFlags=DIGFFS_STOPPED;reads=0;
 identity=8;assert(SlRecover(1)==2&&uncertain);identity=7;
 for(int hr:{DIERR_OTHERAPPHASPRIO,DIERR_INPUTLOST,DIERR_NOTACQUIRED}){
    acquireResult=hr;assert(SlRecover(1)==3&&uncertain&&reads==0&&starts==old);
 }
 acquireResult=E_FAIL;assert(SlRecover(1)==2&&uncertain);
 acquireResult=0;
 std::cout<<"PASS only transient access conflicts allow retry before stop proof, no motor starts\n";
 failRead=2;assert(SlRecover(1)==2&&uncertain&&reads==2);
 failRead=reads=0;assert(SlRecover(1)==1&&reads==2&&!uncertain&&starts==old);
 std::cout<<"PASS invalid effect, reject changed identity and missing second stop, verified release with no motor start\n";
 open();core->output.effects.at("engineVibration").tx.due=ms;startResult=E_HANDLE;assert(step()==0&&SlClose()==2);
 healthFlags=DIGFFS_STOPPED;assert(SlRecover(1)==1);
 std::cout<<"PASS invalid start still requires independent proof when individual stop succeeds\n";
 // Each negative test starts with a new simulated process.
 for(int i=0;i<4;i++){
    uncertain=hardFailure=ownership=false;stopAllResult=unacquireResult=0;
    if(i<2){
      open();core->output.effects.at("detentSpring").effect->stopFailure=E_HANDLE;
      if(!i)stopAllResult=DIERR_INPUTLOST;else unacquireResult=E_FAIL;
      assert(SlClose()==0&&SlRecover(1)==0);
    }else{
      invalid();healthFlags=DIGFFS_STOPPED;
      if(i==2)stopAllResult=E_HANDLE;else unacquireResult=E_FAIL;
      assert(SlRecover(1)==0);
    }
    assert(hardFailure&&uncertain);
 }
 std::cout<<"PASS failed device-wide stop or release blocks reactivation in both shutdown and verification\n";
}
