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
DIERR_INPUTLOST=-9,DIERR_NOTDOWNLOADED=-10, DIENUM_CONTINUE=1, DIEP_GAIN=4,DIEGES_PLAYING=1,DISFFC_STOPALL=1,
DIGFFS_DEVICELOST=1,DIGFFS_POWEROFF=2,DIGFFS_SAFETYSWITCHOFF=4,DIGFFS_USERFFSWITCHOFF=8,DIGFFS_ACTUATORSOFF=16,DIGFFS_PAUSED=32,DIGFFS_STOPPED=64,
DIRECTINPUT_VERSION=1,IID_IDirectInput8W,DI8DEVCLASS_GAMECTRL,DIEDFL_ATTACHEDONLY,DIEDFL_FORCEFEEDBACK,
DISCL_BACKGROUND,DISCL_EXCLUSIVE,DISCL_NONEXCLUSIVE,DIPH_DEVICE,DIPROPAUTOCENTER_OFF,DIPROP_AUTOCENTER,
GUID_Damper,GUID_Friction,GUID_Inertia,TIMERR_NOERROR=0 };
static int c_dfDIJoystick2;
static ULONGLONG ms=1000;
static long long fineUs=0;
static int delayStart,delayPoll,starts,closed,healthFlags,axisX=32767,axisY=32767,startResult;
static bool stoppedEffect,needsPoll=true;
static int polls,states,statusCalls;
static int stopAllResult,unacquireResult,identity=7,reads,failRead,delayStatus;
ULONGLONG GetTickCount64(){return ms;}
int GetModuleHandleW(void*){return 0;}
int timeBeginPeriod(int){return 0;}void timeEndPeriod(int){}
void Sleep(int t){ms+=t;}
bool IsEqualGUID(int a,int b){return a==b;}bool IsWindow(int a){return a;}
struct DIDEVICEINSTANCEW{const wchar_t *tszProductName=L"AB9",*tszInstanceName=L"test";int guidInstance=7;};
enum {DIDC_POLLEDDATAFORMAT=8,DIDC_HIDDEN=0x40000,DIPROP_VIDPID=888};
struct DIDEVCAPS{DWORD dwSize,dwFlags;};
struct DIJOYSTATE2{int lX=32767,lY=32767;};
struct DIPROPDWORD{struct Header{DWORD a,b,c,d;} diph;DWORD dwData;};
struct IDirectInputEffect {
 bool playing=false;
 int setCount=0,stopFailure=0,statusFailure=0;
 DWORD lastGain=0,lastFlags=0;
 int Start(int,int){++starts;ms+=delayStart;delayStart=0;playing=true;return startResult;}
 int Stop(){playing=false;return stopFailure;}
 int SetParameters(DIEFFECT* d,DWORD f){++setCount;lastGain=d->dwGain;lastFlags=f;return 0;}
 int GetEffectStatus(DWORD* s){++statusCalls;*s=playing&&!stoppedEffect;return statusFailure;}
 void Release(){delete this;}
};
static bool hiddenBase=true; static unsigned mockId=0x1000346e;
struct IDirectInputDevice8W{
 int Poll(){++polls;ms+=delayPoll;delayPoll=0;return 0;}
 int GetDeviceState(int,DIJOYSTATE2* s){++states;s->lX=axisX;s->lY=axisY;return 0;}
 int GetForceFeedbackState(DWORD* f){ms+=delayStatus;delayStatus=0;*f=(++reads==failRead)?0:healthFlags;return 0;}
 int CreateEffect(GUID,DIEFFECT*,IDirectInputEffect** e,void*){*e=new IDirectInputEffect;return 0;}
 int SetDataFormat(int*){return 0;}int SetCooperativeLevel(int,int){return 0;}
 int Acquire(){return 0;}int Unacquire(){closed++;return unacquireResult;}
 int GetCapabilities(DIDEVCAPS* c){c->dwFlags=(hiddenBase?DIDC_HIDDEN:0)|(needsPoll?DIDC_POLLEDDATAFORMAT:0);return 0;}
 int GetProperty(int,DIPROPDWORD::Header* p){reinterpret_cast<DIPROPDWORD*>(p)->dwData=mockId;return 0;}
 int SetProperty(int,void*){return 0;}int SendForceFeedbackCommand(int){return stopAllResult;}
 void Release(){delete this;}
};
struct IDirectInput8W{
 int EnumDevices(int,BOOL (*cb)(const DIDEVICEINSTANCEW*,void*),void*,int flags){assert(flags&DIEDFL_INCLUDEHIDDEN);DIDEVICEINSTANCEW d;d.guidInstance=identity;cb(&d,nullptr);return 0;}
 int CreateDevice(int,IDirectInputDevice8W** p,void*){*p=new IDirectInputDevice8W;return 0;}
 void Release(){delete this;}
};
int DirectInput8Create(int,int,int,void** p,void*){*p=new IDirectInput8W;return 0;}
#include "Engine.cpp"
int main(){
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
 assert(SlAbi()==148);
 Sample s{};
 auto step=[&](){ms+=4;return SlStep(&o,100,0,0,0,20000,&s);};
 auto open=[&](){
   delayPoll=delayStart=healthFlags=startResult=0;stoppedEffect=false;axisY=32767;
   assert(SlOpen(1,&o)==1);assert(SlHidden()==1);assert(step()==1&&s.total==9);
   for(int i=0;i<24;i++)assert(step()==1);
 };
 needsPoll=false;polls=states=0;open();
 assert(!s.explicitPoll&&polls==0&&states>=28);
 for(auto& pair:core->output.effects)if(pair.second.effect){
    int b=effectBit(pair.first);assert(pair.second.params->dwDuration==(b==1||b==2||b==4?1000000:2000000));
 }
 auto rpm=core->output.effects.at("engineVibration").effect;
 auto engine=[&](int power){ms+=5;assert(SlStep(&o,100,0,0,power,20000,&s)==1);};
 int begin=rpm->setCount;engine(20);engine(30);engine(40);engine(50);
 assert(s.buzz==20&&rpm->setCount==begin+1);
 engine(60);assert(s.buzz==60&&rpm->setCount==begin+2);
 engine(0);assert(s.buzz==0&&rpm->setCount==begin+3);
 assert(!polls);SlClose();
 std::cout<<"PASS state-only axes and RPM 20 ms coalescing, immediate silence and mixed expiry durations\n";
 needsPoll=true;polls=states=0;o.layout=13;open();assert(polls==states&&polls>0&&s.explicitPoll);
 auto shift=[&](int x,int y,int lock,int gear){
    axisX=x;axisY=y;ms+=5;
    assert(SlStep(&o,100,0,lock,0,20000,&s)==1);
    assert(s.gear==gear&&s.x==x&&s.y==y&&s.limit==lock&&s.total==9);
 };
 shift(21845,32767,1,0);shift(21845,65534,1,4);
 shift(32767,32767,1,0);shift(65535,0,1,5);
 // One tick per rebound, followed by a single neutral sample before sixth.
 shift(37000,2000,1,5);shift(44000,9000,1,5);shift(37000,9000,1,5);
 shift(43690,2000,1,5);shift(65535,32767,1,0);shift(65535,65534,1,6);
 std::cout<<"PASS SlStep retains 5 through lateral and depth rebound and accepts 6 after one neutral sample\n";
 shift(32767,32767,0,0);shift(65535,32767,0,0);shift(65535,65534,0,-1);
 assert(SlClose()==1);o.layout=0;axisX=axisY=32767;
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
 identity=7;assert(SlReopen(1,&o)==1&&starts==saved);
 assert(step()==1&&s.phase>0);assert(SlClose()==1);o.assist=0;
 std::cout<<"PASS same identity guided reopen, refusal of wrong identity or direct start\n";
 int beforeStartup=statusCalls;
 open();for(int i=0;i<250;i++)assert(step()==1);
 assert(statusCalls-beforeStartup==9&&s.playing==9);
 std::cout<<"PASS one staggered startup read per effect\n";
 int base=starts;
 int priorChecks=statusCalls,priorReads=reads;
 for(int i=0;i<1000;i++){
    int n=statusCalls,r=starts;assert(step()==1);
    assert(statusCalls==n&&starts-r<=1);
 }
 assert(starts-base==54&&statusCalls==priorChecks&&reads-priorReads>=26&&reads-priorReads<=27);
 assert(s.playing==9&&s.checkRate>=6&&s.checkRate<=7);
 std::cout<<"PASS zero steady-state effect checks and "<<reads-priorReads<<" device checks in 4 seconds, no routine effect batches\n";
 std::cout<<"PASS 9 channels, 54 renewal starts in 4000 simulated ms\n";
 SlClose();
 for(int gap:{141,249,250,297,499,500,550,1000}){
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
 std::cout<<"PASS interval 141/249/250/297/499/500/550/1000 ms, movement, playback loss, device loss and expiry\n";
 open();SlClose();o.assist=1;
 {
   const int x0=axisX,y0=axisY;
   for(int elapsed:{0,309,310,1000,5000}){
     fineUs=0;axisX=x0;axisY=y0;
     assert(SlOpen(1,&o)==1);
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
 for(int i=0;i<170;i++){
   if(i==60)axisY+=3500;
   assert(step()==1&&s.phase==4&&starts==baseStarts);
 }
 for(int i=0;i<18;i++)assert(step()==1);
 assert(s.phase!=4&&starts>baseStarts);
 axisY-=4500;assert(step()==0&&stage.find("guide overspeed")!=std::string::npos);
 SlClose();o.assist=0;
 std::cout<<"PASS motion resets quiet window, no early Start, fresh guide reference and overspeed trip\n";
 for(int target:{SeqLayout,13}){
   o.layout=target==SeqLayout?13:SeqLayout;
   assert(SlOpen(1,&o)==1&&step()==1&&s.phase==0);assert(SlClose()==1);
   o.layout=target;o.assist=1;
   assert(SlReopen(1,&o)==1);
   int baseline=starts;
   for(int i=0;i<15;i++){
     axisY+=160; // continued movement just after releasing the old layout
     assert(step()==1&&s.phase==4&&starts==baseline);
   }
   for(int i=0;i<123;i++)assert(step()==1&&s.phase==4&&starts==baseline);
   for(int i=0;i<3;i++)assert(step()==1);
   assert(s.phase==1&&starts>baseline&&startup.watchY==axisY);
   for(int i=0;i<3000&&s.phase;i++){
     axisY=startup.ty;axisX=startup.tx;
     assert(step()==1);
   }
   assert(s.phase==0&&SlClose()==1);
   std::cout<<"PASS settled assisted switch into layout "<<target<<" through full pattern\n";
   o.assist=0;axisX=axisY=32767;
 }
 o.layout=0;open();assert(SlClose()==1);o.assist=1;
 assert(SlReopen(1,&o)==1);int quietStarts=starts;
 for(int i=0;i<1249;i++){
   axisY=32767+400*(i%2);
   assert(step()==1&&s.phase==4&&starts==quietStarts);
 }
 assert(step()==0&&stage.find("lever still moving")!=std::string::npos&&starts==quietStarts);
 SlClose();o.assist=0;
 std::cout<<"PASS continuous motion cancels after five seconds with no force starts\n";
 open();assert(SlClose()==1);o.assist=1;
 assert(SlOpen(1,&o)==1);assert(step()==1&&s.phase==1);
 int rcGuide=1;
 for(int i=0;i<30&&rcGuide==1;i++){axisY+=100;rcGuide=step();}
 assert(rcGuide==0&&stage.find("moving away from goal")!=std::string::npos);
 SlClose();o.assist=0;
 std::cout<<"PASS ordinary engage has no extra wait and reports guide deviation reason\n";
 for(int test=0;test<9;test++){
   open();int before=closed;int count=starts;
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
     case 5:ms+=400;break;
     case 7:assert(SlClose()==1&&closed==before+1);continue;
   }
   int next=step();
   if(test==3)assert(SlRetryKind()==0);
   if(test==1||test==2)assert(SlRetryKind()==3);
   if(!test){assert(next==1&&closed==before&&s.playing==9);for(int i=0;i<500;i++)assert(step()==1);}
   else assert(next==0&&closed==before+1);
   SlClose();
 }
 std::cout<<"PASS 531 ms recovery without unacquiring, abort on movement, lost playback, device loss, repeated delay, expiry, 1000 ms, STOP and lost access\n";

 // Same low gain and unchanged payloads: all channels must bypass the cache.
 open();
 for(auto& pair:core->output.effects)if(auto e=pair.second.effect)e->setCount=0;
 delayPoll=533;assert(step()==2);assert(step()==1&&s.refreshes==1);
 for(auto& pair:core->output.effects)if(auto e=pair.second.effect){
    assert(e->setCount==1 && (e->lastFlags&DIEP_GAIN) && (e->lastFlags&DIEP_TYPESPECIFICPARAMS));
 }
 assert(step()==1&&core->output.effects.at("slotSpring").effect->setCount==1);
 SlClose();
 o.gain=12;open();for(int i=0;i<260;i++)assert(step()==1);
 assert(s.gain==12);
 report=0;delayStatus=533;healthFlags=DIGFFS_STOPPED;
 assert(step()==2&&delayed=="status 533 ms");
 assert(s.playing==9&&s.flags==DIGFFS_STOPPED);
 int beforeRecheck=statusCalls;assert(step()==1&&s.gain==3&&s.refreshes==1);assert(statusCalls-beforeRecheck==9);
 for(auto& pair:core->output.effects)if(auto e=pair.second.effect)assert(e->lastGain==300);
 for(int i=0;i<150;i++)assert(step()==1);
 assert(s.gain==12);o.gain=3;
 core->output.effects.at("neutralSpring").effect->statusFailure=E_HANDLE;
 core->output.effects.at("detentSpring").effect->playing=false;
 health();assert(sample.statusError==256&&sample.missing==512);
 SlClose();
 std::cout<<"PASS 533 ms stall, nine forced writes, gain capped at 3%, ramp restoration, cache and per-effect diagnostics\n";
 auto invalid=[&](){
    open();core->output.effects.at("detentSpring").effect->stopFailure=E_HANDLE;
    startResult=E_HANDLE;assert(step()==0);assert(SlClose()==2);
    assert(uncertain&&ownership&&!hardFailure);
 };
 invalid();int old=starts;healthFlags=DIGFFS_STOPPED;reads=0;
 identity=8;assert(SlRecover(1)==2&&uncertain);identity=7;
 failRead=2;assert(SlRecover(1)==2&&uncertain&&reads==2);
 failRead=reads=0;assert(SlRecover(1)==1&&reads==2&&!uncertain&&starts==old);
 std::cout<<"PASS invalid effect, reject changed identity and missing second stop, verified release with no motor start\n";
 open();startResult=E_HANDLE;assert(step()==0&&SlClose()==2);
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
