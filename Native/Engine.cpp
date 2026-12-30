// GPL-3.0-or-later. DirectInput acquisition and effect handling adapted from
// Ken Monteith's BonusFFB DeviceInfo.cpp. See PORT.md for differences.
#include "Core.h"
#include "VibrationLimiter.h"
static VibrationLimiter vibrationLimiter;
#include "ReleasePolicy.h"
#include <cwctype>
#include <cstdio>
#include <chrono>
static Traffic traffic;
static constexpr int HealthIntervalMs=1000;
static int peakOperation=0,peakDuration=0;
// Read-only diagnostics on the existing single worker. No extra device calls.
static long long stepDiUs=0,priorDiUs=0;
static long long positionTimeUs(){
#ifdef SIMULATE_DRIVER
 return (long long)GetTickCount64()*1000+fineUs;
#else
 static const long long frequency=[](){
    LARGE_INTEGER f{};
    return QueryPerformanceFrequency(&f)?f.QuadPart:0LL;
 }();
 LARGE_INTEGER t{};
 if(frequency<=0||!QueryPerformanceCounter(&t)||t.QuadPart<0)return -1;
 return t.QuadPart/frequency*1000000LL+(t.QuadPart%frequency)*1000000LL/frequency;
#endif
}
// 1 poll, 2 state, 3 parameters, 4 start, 5 device status, 6 effect status.
template<class F> static HRESULT timed(int op,F call){
 using namespace std::chrono;
#ifdef SIMULATE_DRIVER
 long long t=positionTimeUs();
#else
 auto t=steady_clock::now();
#endif
 HRESULT result=call();
#ifdef SIMULATE_DRIVER
 auto us=positionTimeUs()-t;
#else
 auto us=duration_cast<microseconds>(steady_clock::now()-t).count();
#endif
 stepDiUs+=us;
 if(us>peakDuration||!peakOperation){
    peakOperation=op;peakDuration=int(std::min<long long>(us,2147483647));
 }
 traffic.latency(op,int(std::min<long long>(us,2147483647)));
 if(op==5||op==6)++traffic.checks;
 if(op==3)++traffic.writes;
 if(op==4)++traffic.starts;
 return result;
}
#define API extern "C" __declspec(dllexport) int __cdecl
struct Sample { int x,y,gear,grind,flags,updates,playing,total,phase,gain,buzz,rumble,wall,mask,unavailable,setupMs,peakMs,lockPercent,neutral,ready,limit,exitTenths,exitCap,pollRate,writeRate,startRate,skipRate,callUs,callKind,missing,statusError,refreshes,checkRate,explicitPoll,geometryPending,sourceSlot,crossPercent; };
static_assert(sizeof(Options)==108 && sizeof(Sample)==148,"interop");
static IDirectInput8W* di=nullptr;
static IDirectInputDevice8W* dev=nullptr;
static Core* core=nullptr;
static GUID selected{};
static int matches=0;
static bool active=false,precision=false,uncertain=false;
static ULONGLONG epoch=0,nextRpm=0;
static int priorClutch=-1,priorState=-1;
static unsigned phaseIndex(int bit){
 switch(bit){
 case 128:return 0;case 256:return 1;case 512:return 2;
 case 8:return 3;case 16:return 4;case 32:return 5;case 64:return 6;
 case 1:return 7;case 2:return 8;default:return 9;
 }
}
static ULONGLONG previous=0,guideRenewal=0,report=0,nextGuide=0;
static Options opt{};
static bool guideAbort=false,nearStall=false;
static GUID pinned{};
static bool havePin=false;
static bool retryNear=false;
static int previousGoal=0;
static Sample sample{};
static std::string stage;
static HRESULT code=S_OK;
static StallGate gate;
struct Recheck {};
static bool steady=false,guidePending=false;
static ULONGLONG guideExpires=0;
static constexpr unsigned GuideLifeMs=250,GuideRefreshMs=80;
static std::string delayed;
static void leases(ULONGLONG now){
 for(auto& kv:core->output.effects){
    auto& e=kv.second;
    if(e.effect && !e.tx.idle && !StallGate::alive(now,e.tx.expires)){
        stage="expired or near expiry "+kv.first;code=E_ABORT;throw 1;
    }
 }
}
// No stale snapshot is published. Return to the host for fresh telemetry
// before calculating any further commands. Never retry a failed driver call.
static void boundary(const char* operation,const std::string* effect=nullptr){
 auto now=GetTickCount64();
 if(gate.pending && !gate.eligible(now,steady)){
    stage="recheck timeout";code=E_ABORT;throw 1;
 }
 if(now-previous<=50)return;
 delayed=std::string(operation)+(effect?" "+*effect:"")+" "+std::to_string(now-previous)+" ms";
 if(!steady||gate.pending||now-previous>=1000){
    stage="late "+delayed;code=E_ABORT;throw 1;
 }
 gate.pending=true;gate.since=previous;
 leases(now);
 throw Recheck{};
}
static ULONGLONG started=0,slowMs=0;
static std::string slowCall;
static void measured(ULONGLONG before,const std::string& name){
 auto dt=GetTickCount64()-before;
 if(dt>=slowMs){slowMs=dt;slowCall=name;}
}
static void timing(const std::string& why,ULONGLONG from,int limit){
 auto dt=GetTickCount64()-from;
 if(dt>ULONGLONG(limit)){
    code=E_ABORT;
    stage=why+" "+std::to_string(dt)+" ms (limit "+std::to_string(limit)+" ms)";
    throw 1;
 }
}
static void check(HRESULT hr,const std::string& context){
 if(FAILED(hr)||hr==DI_DOWNLOADSKIPPED){stage=context;code=hr;throw 1;}
}
static BOOL CALLBACK findBase(const DIDEVICEINSTANCEW* d,void*){
 std::wstring name=std::wstring(d->tszProductName)+L" "+d->tszInstanceName;
 for(auto& ch:name)ch=(wchar_t)towupper(ch);
 if(name.find(L"AB9")!=std::wstring::npos){
    ++matches; selected=d->guidInstance;
 }
 return DIENUM_CONTINUE;
}
// Diagnostic only. Never acquire an input-only device or send mode commands.
static BOOL CALLBACK findInputOnlyBase(const DIDEVICEINSTANCEW* d,void* context){
 if(d->guidProduct.Data1==0x1000346eu)*static_cast<bool*>(context)=true;
 return DIENUM_CONTINUE;
}
static int visibility=-1;
static int inspectBase(IDirectInputDevice8W* device){
 DIDEVCAPS caps{};caps.dwSize=sizeof caps;
 check(device->GetCapabilities(&caps),"AB9 capabilities");
 const bool hidden=(caps.dwFlags&DIDC_HIDDEN)!=0;
 DIPROPDWORD prop{};prop.diph={sizeof prop,sizeof prop.diph,0,DIPH_DEVICE};
 check(device->GetProperty(DIPROP_VIDPID,&prop.diph),"AB9 identity");
 if(prop.dwData!=0x1000346eu)check(E_FAIL,"unrecognised AB9 model");
 return hidden?1:0;
}
API SlHidden(){return visibility;}
static Startup startup;
static bool waitingForRest=false;
static constexpr int RecoveryWindowMs=30000;
static ULONGLONG restingSince=0,recoveryEnd=0;
static int restResets=0,peakRestDelta=0;
static bool seenNeutral=false;
static GainRamp ramp,drivingRamp;
// Only these preallocated effects may play before the guide is released.
static bool support(const std::string& key){
 return key=="slotSpring"||key=="neutralSpring"||key=="damper";
}
static IDirectInputEffect* assist=nullptr;
struct Passive {
 DIEFFECT desc{};
 DICONDITION axes[2]{};
 void configure(int strength){
   desc.dwSize=sizeof desc;desc.dwFlags=DIEFF_CARTESIAN|DIEFF_OBJECTOFFSETS;
   desc.dwDuration=StallGate::durationUs;desc.dwGain=10000;desc.dwTriggerButton=DIEB_NOTRIGGER;
   desc.cAxes=2;desc.rgdwAxes=AXES;desc.rglDirection=FORWARDBACK;
   desc.cbTypeSpecificParams=sizeof axes;desc.lpvTypeSpecificParams=axes;
   for(auto& a:axes)a={0,strength*100,strength*100,10000,10000,0};
 }
};
static Passive passive[4];
static void resistance(int i,const char* name,const GUID& type,int n){
 auto& d=passive[i];d.configure(n);
 core->output.addEffect(name,{type,&d.desc});
}
static int flag(const std::string& key){
 if(key=="engineVibration")return 1;
 if(key=="rumble")return 2;
 if(key=="rumblePushback")return 4;
 if(key=="damper")return 8;
 if(key=="friction")return 16;
 if(key=="inertia")return 32;
 if(key=="torqueSpring")return 64;
 return 0;
}
static bool wanted(int bit){
 switch(bit){
 case 1:return opt.rpm>0;
 case 2:return opt.grind>0;
 case 4:return opt.grind>0;
 case 8:return opt.damper>0;
 case 16:return opt.friction>0;
 case 64:return opt.layout!=SeqLayout&&opt.retention>0;
 case 32:return opt.inertia>0;
 default:return true;
 }
}
static std::string cleanup;
static bool ownership=false,hardFailure=false,invalidStop=false;
static std::string proof;
static void checkChannel(HRESULT hr,const std::string& name){
 // Even a successful subsequent individual Stop does not prove a stale
 // effect reference was valid. Require independent device verification.
 if(hr==E_HANDLE){invalidStop=ownership=uncertain=true;}
 check(hr,name);
}
static int effectBit(const std::string& name){
 if(name=="slotSpring")return 128;
 if(name=="neutralSpring")return 256;
 if(name=="detentSpring")return 512;
 return flag(name);
}
static GUID lostId{};
static bool lostAccess(HRESULT hr){
 return hr==HRESULT(DIERR_NOTEXCLUSIVEACQUIRED)||hr==DIERR_NOTACQUIRED||hr==DIERR_INPUTLOST;
}
static void stopped(HRESULT hr,const std::string& operation,bool regularEffect=false){
 if(FAILED(hr)){
   uncertain=true;
   if(regularEffect && hr==E_HANDLE){invalidStop=true;ownership=true;}
   else if(lostAccess(hr))ownership=true;
   else if(hr!=HRESULT(DIERR_NOTDOWNLOADED))hardFailure=true;
   char number[16];std::snprintf(number,sizeof number,"0x%08X",(unsigned)hr);
   cleanup+=" | "+operation+" "+number;
 }
}
static void releaseAssist(){
 if(assist){stopped(assist->Stop(),"stop assist");assist->Release();assist=nullptr;}
}
// Scale copies only. Offsets, dead bands, durations and directions are geometry/timing.
struct OutputFrame {
 DIEFFECT params;
 DICONDITION axes[2]{};
 DIPERIODIC wave{};
 DICONSTANTFORCE push{};
 OutputFrame(const GUID& type,const DIEFFECT& raw,int percent):params(raw){
   if(percent<1||percent>100||!raw.lpvTypeSpecificParams)check(E_INVALIDARG,"gain payload");
   params.dwGain=10000;
   auto scale=[percent](long v){return std::clamp(v,-10000L,10000L)*percent/100;};
   auto cap=[percent](DWORD v){return (std::min<DWORD>(v,10000)*percent+50)/100;};
   if(IsEqualGUID(type,GUID_Triangle)){
     if(raw.cbTypeSpecificParams!=sizeof wave)check(E_INVALIDARG,"periodic payload");
     wave=*static_cast<DIPERIODIC*>(raw.lpvTypeSpecificParams);
     wave.dwMagnitude=cap(wave.dwMagnitude);wave.lOffset=scale(wave.lOffset);
     params.lpvTypeSpecificParams=&wave;
   }else if(IsEqualGUID(type,GUID_ConstantForce)){
     if(raw.cbTypeSpecificParams!=sizeof push)check(E_INVALIDARG,"push payload");
     push.lMagnitude=scale(static_cast<DICONSTANTFORCE*>(raw.lpvTypeSpecificParams)->lMagnitude);
     params.lpvTypeSpecificParams=&push;
   }else{
     if(!raw.cAxes||raw.cAxes>2||raw.cbTypeSpecificParams!=sizeof(DICONDITION)*raw.cAxes)check(E_INVALIDARG,"condition payload");
     std::memcpy(axes,raw.lpvTypeSpecificParams,raw.cbTypeSpecificParams);
     params.lpvTypeSpecificParams=axes;
     for(DWORD i=0;i<raw.cAxes;i++){
       auto& a=axes[i];
       a.lOffset=std::clamp(a.lOffset,-10000L,10000L);
       a.lPositiveCoefficient=scale(a.lPositiveCoefficient);
       a.lNegativeCoefficient=scale(a.lNegativeCoefficient);
       a.dwPositiveSaturation=cap(a.dwPositiveSaturation);
       a.dwNegativeSaturation=cap(a.dwNegativeSaturation);
     }
   }
 }
};
static void createChannels(bool reserveGuide=false){
 // Reserve the three mechanical channels first on devices with limited memory.
 for(int group=0;group<2;group++)for(auto& item:core->output.effects){
    auto& e=item.second;
    int bit=flag(item.first);
    if((bit!=0)!=(group!=0))continue;
    if(reserveGuide&&bit==64)continue;
    if(e.effect||!wanted(bit)||(bit&sample.unavailable))continue;
    OutputFrame initial(e.type,*e.params,std::min(3,opt.gain));
    auto createAt=GetTickCount64();
    HRESULT hr=dev->CreateEffect(e.type,&initial.params,&e.effect,nullptr);
    measured(createAt,"create "+item.first);
    if(FAILED(hr)&&bit && (hr==DIERR_UNSUPPORTED || hr==HRESULT(DIERR_DEVICEFULL) || hr==DIERR_INVALIDPARAM)){
        sample.unavailable|=bit;
        if(e.effect){e.effect->Release();e.effect=nullptr;}
        continue;
    }
    check(hr,"create "+item.first);
    if(!e.effect)check(E_FAIL,"missing "+item.first);
    ++sample.total;e.dirty=true;e.tx={};
 }
}
static void refresh(const Options& next){
 if(!acceptable(next)||next.mode!=opt.mode)check(E_INVALIDARG,"live settings");
 if(!memcmp(&opt,&next,sizeof opt))return;
 if(next.layout!=opt.layout){
   if(opt.mode)check(E_INVALIDARG,"stop before layout change");
   auto replacement=new Core(next);delete core;core=replacement;
 }
 if(next.assist!=opt.assist)check(E_INVALIDARG,"startup method changed");
 opt=next;core->tune(opt);
 if(!opt.mode)return;
 passive[0].configure(opt.damper);passive[1].configure(opt.friction);passive[2].configure(opt.inertia);
 for(auto& item:core->output.effects)item.second.dirty=true;
}

static void poll(){
 ++traffic.polls;if(sample.explicitPoll)check(timed(1,[]{return dev->Poll();}),"Poll");
 DIJOYSTATE2 js{};
 check(timed(2,[&]{return dev->GetDeviceState(sizeof js,&js);}),"GetDeviceState");
 if(!valid(js.lX,0,65535)||!valid(js.lY,0,65535))check(E_FAIL,"axis range");
 sample.x=js.lX; sample.y=js.lY;
}
static void deviceHealth(){
 DWORD flags=0;check(timed(5,[&]{return dev->GetForceFeedbackState(&flags);}),"GetForceFeedbackState");
 sample.flags=flags;
 if(flags&(DIGFFS_DEVICELOST|DIGFFS_POWEROFF|DIGFFS_SAFETYSWITCHOFF|DIGFFS_USERFFSWITCHOFF|DIGFFS_ACTUATORSOFF|DIGFFS_PAUSED))
    check(E_ABORT,"power, actuator, safety or pause flag");
}
// One staggered startup sample per created effect. A stall still requires
// fresh synchronous checks of every channel before accepting the next shift.
// Allocated, silent transient channels are deliberately stopped. Never
// exempt a spring, a passive effect or an active transient from verification.
static int expectedPlayback(){
 int n=sample.total;
 for(auto& kv:core->output.effects)if(kv.second.effect&&kv.second.tx.idle)--n;
 return n;
}
static void effectHealth(ULONGLONG now,bool full){
 for(auto& item:core->output.effects){
    auto& e=item.second;
    if(!e.effect||e.tx.idle||(!full&&(!e.tx.statusDue||now<e.tx.statusDue)))continue;
    DWORD state=0;int bit=effectBit(item.first);
    HRESULT hr=timed(6,[&]{return e.effect->GetEffectStatus(&state);});
    if(sample.mask&bit)--sample.playing;
    sample.mask&=~bit;sample.missing&=~bit;sample.statusError&=~bit;
    if(FAILED(hr))sample.statusError|=bit;
    else if(state&DIEGES_PLAYING){++sample.playing;sample.mask|=bit;}
    else sample.missing|=bit;
    e.tx.statusDue=0;
    if(!full)break;
 }
}
static void health(){deviceHealth();effectHealth(GetTickCount64(),true);}
static bool layoutPaused=false;
static void stopLayout(){
 releaseAssist();
 if(core){
   for(auto& item:core->output.effects){
     auto e=item.second.effect;
     if(e){if(active)stopped(e->Stop(),"stop "+item.first,true);e->Release();}
   }
   delete core;core=nullptr;
 }
 if(dev){
   if(active){
      HRESULT all=dev->SendForceFeedbackCommand(DISFFC_STOPALL);
      stopped(all,"stop all");
      if(nearStall){
         // A near miss must have independent stop confirmation before retry.
         nearStall=!uncertain && havePin && verifyQuiet(IsEqualGUID(selected,pinned),[&]{return all==DI_OK;},[]{
            Sleep(35);DWORD flags=0;
            return dev->GetForceFeedbackState(&flags)==DI_OK && (flags&DIGFFS_STOPPED) &&
                !(flags&(DIGFFS_DEVICELOST|DIGFFS_POWEROFF|DIGFFS_PAUSED|DIGFFS_SAFETYSWITCHOFF|DIGFFS_USERFFSWITCHOFF|DIGFFS_ACTUATORSOFF));
         });
      }
      if(invalidStop){
         if(all!=DI_OK)hardFailure=true;
         else cleanup+=" | STOPALL accepted";
      }
   }
 }
}
static void closeDevice(){
 layoutPaused=false;
 stopLayout();
 if(dev){
   auto release=dev->Unacquire();
   if(FAILED(release)||(invalidStop&&release!=DI_OK))hardFailure=true;
   if(invalidStop&&release==DI_OK)cleanup+=" | unacquired";
   stopped(release,"unacquire");
   dev->Release();dev=nullptr;
 }
 if(di){di->Release();di=nullptr;}
 if(active&&uncertain&&!hardFailure&&(ownership||lostAccess(code))){
   lostId=selected;ownership=true;
 }
 active=false;
 if(precision){timeEndPeriod(1);precision=false;}
}
// 2 = ownership loss pending proof, 0 = hard interlock, 3 = clean loss.
API SlClose(){
 closeDevice();
 return releaseResult(uncertain,hardFailure,ownership,lostAccess(code),guideAbort);
}
// Recovery has no path to Start, CreateEffect or actuator enable.
API SlRecover(HWND window){
 if(!uncertain||!ownership||hardFailure||di||dev||core||!IsWindow(window))return 0;
 IDirectInput8W* local=nullptr;IDirectInputDevice8W* base=nullptr;
 bool acquired=false,confirmed=false,accessBusy=false;
 proof=" | fresh stop verification";
 try{
   check(DirectInput8Create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,(void**)&local,nullptr),"recovery interface");
   matches=0;
   check(local->EnumDevices(DI8DEVCLASS_GAMECTRL,findBase,nullptr,DIEDFL_ATTACHEDONLY|DIEDFL_FORCEFEEDBACK|DIEDFL_INCLUDEHIDDEN),"recovery enumeration");
   if(matches!=1||!IsEqualGUID(selected,lostId))check(E_FAIL,"same AB9 required");
   proof+=" | same AB9";
   check(local->CreateDevice(lostId,&base,nullptr),"recovery device");
   inspectBase(base);
   check(base->SetDataFormat(&c_dfDIJoystick2),"recovery format");
   check(base->SetCooperativeLevel(window,DISCL_BACKGROUND|DISCL_EXCLUSIVE),"recovery cooperation");
   auto access=base->Acquire();
   accessBusy=access==DIERR_OTHERAPPHASPRIO||lostAccess(access);
   check(access,"recovery acquire");acquired=true;
   proof+=" | acquired";
   confirmed=verifyQuiet(IsEqualGUID(selected,lostId),[&](){
      auto hr=base->SendForceFeedbackCommand(DISFFC_STOPALL);
      if(hr!=DI_OK){hardFailure=true;check(FAILED(hr)?hr:E_FAIL,"recovery stop all");}
      proof+=" | STOPALL accepted";
      return true;
   },[&](){
      Sleep(35);DWORD flags=0;
      check(base->GetForceFeedbackState(&flags),"recovery state");
      if(!(flags&DIGFFS_STOPPED)||(flags&(DIGFFS_DEVICELOST|DIGFFS_POWEROFF|DIGFFS_PAUSED)))check(E_FAIL,"driver stop unverified");
      proof+=" | stopped";
      return true;
   });
 }catch(...){}
 if(base){
   if(acquired){
      auto hr=base->Unacquire();
      if(hr!=DI_OK){hardFailure=true;confirmed=false;code=FAILED(hr)?hr:E_FAIL;stage="verification unacquire failed";}
      else proof+=" | unacquired";
   }
   base->Release();
 }
 if(local)local->Release();
 if(confirmed){uncertain=ownership=invalidStop=false;stage="stop verified";code=S_OK;return 1;}
 // 3 is retryable only before STOPALL, on the original, uniquely identified AB9.
 return hardFailure?0:accessBusy?3:2;
}
API SlAbi(){return 203;}
API SlCrossPercent(){return SlotPattern::crossPercent;}
API SlStepPeak(int* duration){
 if(duration)*duration=peakDuration;
 return peakOperation;
}
API SlStepDiUs(int* prior){
 if(prior)*prior=int(std::min<long long>(2147483647,priorDiUs));
 return int(std::min<long long>(2147483647,stepDiUs));
}
// Only known transient errors permit a new *guided* session, after release.
static bool missingBase=false,reopenBusy=false;
API SlRetryKind(){
 if(hardFailure)return 0;
 if(guideAbort)return nearStall&&!uncertain&&havePin?5:0;
 if(reopenBusy)return 4; // original device, Acquire denied before setup or motion
 if(code==HRESULT(DIERR_UNPLUGGED)||code==HRESULT(DIERR_NOTFOUND)||code==HRESULT(0x8007048F))return 2; // device removed
 if(lostAccess(code)||code==DIERR_OTHERAPPHASPRIO||code==E_HANDLE)return 1;
 if(missingBase)return 2;
 if(code==E_ABORT&&(stage=="lever moved during stall"||stage=="shift or status change during stall"||
    stage=="effect not playing after stall"||stage=="settings changed during stall"||
    stage=="recheck timeout"||stage.find("expired or near expiry ")==0||
    stage.find("guide recheck ")==0||stage.find("guide position ")==0||stage.find("guide renewal ")==0||
    stage.find("resource update ")==0||stage.find("recovery sample ")==0||stage.find("late ")==0||stage.find("poll interval ")==0||stage.find("driver tick ")==0))return 3;
 return 0;
}
API SlError(wchar_t* out,int length){
 if(!out||length<16)return 0;
 auto msg=((gate.pending||guidePending) && code==S_OK?delayed:stage)+" | setup "+std::to_string(sample.setupMs)+" ms";
 if(!slowCall.empty())msg+=" | slowest "+slowCall+" "+std::to_string(slowMs)+" ms";
 msg+=cleanup+proof;
 swprintf(out,length,L"%ls (0x%08X)%ls",std::wstring(msg.begin(),msg.end()).c_str(),(unsigned)code,uncertain?L" - stop uncertain":L"");
 return 1;
}
using Prepare=int (__cdecl*)();
static void resetSessionState(Options* config){
   guideAbort=ownership=hardFailure=invalidStop=false;cleanup.clear();proof.clear();opt=*config;sample={};gate={};steady=false;delayed.clear();stage="opening";code=S_OK;
   if(!acceptable(opt))check(E_INVALIDARG,"settings");
   startup={};waitingForRest=false;ramp=drivingRamp={};started=GetTickCount64();slowMs=0;slowCall.clear();active=false;
   if(opt.mode!=2)opt.rpm=opt.grind=0;
   vibrationLimiter={};epoch=nextRpm=0;priorClutch=priorState=-1;
}
// Shared by acquisition, verified recovery and a continuous layout change.
static void initialiseLayout(bool retry){
   core=new Core(opt);
   if(opt.mode)health();
   if(opt.mode==2){
     resistance(0,"damper",GUID_Damper,opt.damper);
     resistance(1,"friction",GUID_Friction,opt.friction);
     resistance(2,"inertia",GUID_Inertia,opt.inertia);
   }
   // Prepare all requested effects unstarted, before the live watchdog begins.
   if(opt.mode)createChannels(opt.assist!=0);
   for(int i=0;i<3;i++){poll();Sleep(3);}
   seenNeutral=false;nextGuide=0;
   if(opt.mode==2 && opt.assist){
      // The initial reference is the actual lever, never the final centre.
      passive[3].configure(100);
      auto& guide=passive[3];guide.desc.dwDuration=GuideLifeMs*1000; // never extend the unobserved travel window
      guide.desc.dwGain=std::min(2,opt.gain)*100;
      guide.axes[0].lOffset=joystickPositionToFFBOffset(sample.x);
      guide.axes[1].lOffset=joystickPositionToFFBOffset(sample.y);
      auto prep=GetTickCount64();
      check(dev->CreateEffect(GUID_Spring,&guide.desc,&assist,nullptr),"startup spring");
      measured(prep,"startup spring");
      int goal=core->homeX();
      // Device setup may have blocked while the lever moved.
      poll();
      // Ordinary starts use the same silent dwell as layout switches and recovery.
      // Never reset the deadline of an existing recovery cycle.
      if(!retry)recoveryEnd=GetTickCount64()+RecoveryWindowMs;
      waitingForRest=true;
      restResets=peakRestDelta=0;
      restingSince=GetTickCount64();
      auto posUs=positionTimeUs();
      check(posUs<0?E_ABORT:S_OK,"guide clock unavailable");
      startup.begin(sample.x,sample.y,opt.layout==SeqLayout?32767:goal,GetTickCount64(),posUs);
   }
   sample.setupMs=int(GetTickCount64()-started);
   timing("device setup",started,3000);

   if(!retry&&opt.mode==2){pinned=selected;havePin=true;}
   if(!precision)precision=timeBeginPeriod(1)==TIMERR_NOERROR;
   stepDiUs=priorDiUs=0;previous=GetTickCount64();guidePending=false;guideExpires=0;guideRenewal=report=0;traffic={};traffic.since=previous;
}
// Only the owning worker may enter this short, silent interval. No reacquisition
// here: a lost device must go through close and the full preparation callback.
API SlPauseLayout(){
 if(!dev||!di||!core||!active||!havePin||!IsEqualGUID(selected,pinned)||
    opt.mode!=2||assist||sample.phase||gate.pending||guidePending||uncertain||hardFailure)return 0;
 try{
   stopLayout();
   if(uncertain||hardFailure)return 0;
   active=false;
   deviceHealth();
   layoutPaused=true;
   return 1;
 }catch(...){return 0;}
}
API SlChangeLayout(Options* config){
 if(!layoutPaused||!dev||core||!config||config->mode!=2||!config->assist)return 0;
 layoutPaused=false;
 try{
   const auto explicitPoll=sample.explicitPoll;
   resetSessionState(config);
   sample.explicitPoll=explicitPoll;
   recoveryEnd=GetTickCount64()+RecoveryWindowMs;
   retryNear=nearStall=missingBase=reopenBusy=false;
   deviceHealth();
   initialiseLayout(true);
   return 1;
 }catch(...){return 0;}
}
static int openBase(HWND window,Options* config,bool retry,Prepare prepare,bool automatic=false){
 retryNear=automatic && nearStall;
 nearStall=false;
 missingBase=reopenBusy=false;
 if(!retry)havePin=false;
 if(uncertain||di||!config)return 0;
 try {
   if(!IsWindow(window))check(E_INVALIDARG,"window");
   resetSessionState(config);
   check(DirectInput8Create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,(void**)&di,nullptr),"DirectInput");
   matches=0;
   check(di->EnumDevices(DI8DEVCLASS_GAMECTRL,findBase,nullptr,DIEDFL_ATTACHEDONLY|DIEDFL_FORCEFEEDBACK|DIEDFL_INCLUDEHIDDEN),"enumerate");
   missingBase=matches==0;
   if(missingBase){
      bool present=false;
      if(SUCCEEDED(di->EnumDevices(DI8DEVCLASS_GAMECTRL,findInputOnlyBase,&present,DIEDFL_ATTACHEDONLY|DIEDFL_INCLUDEHIDDEN))&&present)
         check(E_FAIL,"no AB9 FFB device (AB9 input only) - switch to Flight Base mode in Pit House");
   }
   if(matches!=1)check(E_FAIL,matches?"multiple AB9 devices":"no AB9 FFB device");
   if(retry&&(!havePin||!IsEqualGUID(pinned,selected)||opt.mode!=2||!opt.assist))
      check(E_FAIL,"guided recovery requires original AB9");
   check(di->CreateDevice(selected,&dev,nullptr),"open AB9");
   check(dev->SetDataFormat(&c_dfDIJoystick2),"format");
   visibility=inspectBase(dev);
   DIDEVCAPS formatCaps{};formatCaps.dwSize=sizeof formatCaps;
   check(dev->GetCapabilities(&formatCaps),"format capabilities");
   sample.explicitPoll=(formatCaps.dwFlags&DIDC_POLLEDDATAFORMAT)?1:0;

   check(dev->SetCooperativeLevel(window,DISCL_BACKGROUND|(opt.mode?DISCL_EXCLUSIVE:DISCL_NONEXCLUSIVE)),"cooperative level");
   if(opt.mode){
     DIPROPDWORD p{};p.diph={sizeof p,sizeof p.diph,0,DIPH_DEVICE};p.dwData=DIPROPAUTOCENTER_OFF;
     auto hr=dev->SetProperty(DIPROP_AUTOCENTER,&p.diph);
     if(hr!=DIERR_UNSUPPORTED)check(hr,"autocentre");
   }
   auto access=dev->Acquire();
   reopenBusy=retry&&(access==DIERR_OTHERAPPHASPRIO||lostAccess(access));
   check(access,"acquire");
   if(opt.mode){
     check(dev->SendForceFeedbackCommand(DISFFC_RESET),"reset effects");
     const int prepared=prepare?prepare():0;
     // -1 means the configuration port could not be opened. Pin identity only,
     // never authorise effects. A retry must acquire and prepare from scratch.
     if(prepared==-1 && !retry && opt.mode==2 && opt.assist){pinned=selected;havePin=true;}
     if(prepared!=1)check(E_ABORT,"base preparation failed");
   }
   initialiseLayout(retry);
   return 1;
 }catch(...){closeDevice();return 0;}
}
#ifdef SIMULATE_DRIVER
static int fakePrepare(){return 1;}
#define DEFAULT_PREP =fakePrepare
#else
#define DEFAULT_PREP
#endif
API SlOpen(HWND window,Options* config,Prepare prepare DEFAULT_PREP){return openBase(window,config,false,prepare);}
#ifdef SIMULATE_DRIVER
static int SlReopen(HWND window,Options* config,Prepare prepare DEFAULT_PREP){
 recoveryEnd=GetTickCount64()+RecoveryWindowMs;return openBase(window,config,true,prepare);
}
#endif
// Automatic retries wait passively until stable and inherit
// the remaining session budget, including time spent in device setup.
API SlResume(HWND window,Options* config,int remainingMs,Prepare prepare DEFAULT_PREP){
 if(remainingMs<=0||remainingMs>RecoveryWindowMs){code=E_INVALIDARG;stage="recovery deadline";return 0;}
 recoveryEnd=GetTickCount64()+remainingMs;
 return openBase(window,config,true,prepare,true);
}
API SlStep(Options* live,int clutch,int throttle,int limit,int magnitude,int period,Sample* data){
 priorDiUs=stepDiUs;stepDiUs=0;peakOperation=peakDuration=0;
 if(!core||!dev||!data)return 0;
 try{
   auto now=GetTickCount64();

   const bool revalidate=guidePending;
   const auto gap=now-previous;
   if(revalidate){
       if(!assist||gap>StallGate::windowMs)check(E_ABORT,"recheck timeout");
   }else if(assist && gap>100 && gap<=StallGate::windowMs){
       // Ask the host for current settings/telemetry before touching the device.
       guidePending=true;
       delayed="guide interval "+std::to_string(gap)+" ms";
       throw Recheck{};
   }else if(gate.pending){
       if(!gate.eligible(now,steady))check(E_ABORT,"recheck timeout");
       leases(now);
   }else if(now-previous>100 && now-previous<1000 && steady && active && !assist && opt.mode==2){
       delayed="poll interval "+std::to_string(now-previous)+" ms";
       gate.pending=true;gate.interval=true;gate.since=previous;
       leases(now);
       throw Recheck{};
   }else timing("poll interval",previous,100);
   previous=now;poll();
   const auto posUs=assist?positionTimeUs():0LL;
   if(posUs<0){guideAbort=true;check(E_ABORT,"guide clock unavailable");}
   measured(now,"poll");
   if(!live)check(E_INVALIDARG,"settings pointer");
   Options desired=*live;
   if(!acceptable(desired))check(E_INVALIDARG,"live settings");
   sample.geometryPending=deferStroke(desired,opt,sample.y);
   bool changed=memcmp(&desired,&opt,sizeof opt)!=0;
   if((revalidate||gate.pending) && changed)check(E_ABORT,"settings changed during stall");
   if(revalidate){
       deviceHealth();
       if(waitingForRest){
           // A gap cannot count towards the quiet period.
           restingSince=now;startup.watchX=sample.x;startup.watchY=sample.y;
           ++restResets;
       }else{
           auto liveEffect=[](IDirectInputEffect* effect){
              DWORD state=0;
              check(timed(6,[&]{return effect->GetEffectStatus(&state);}),"recheck effect status");
              if(!(state&DIEGES_PLAYING))check(E_ABORT,"effect not playing after stall");
           };
           if(!guideExpires||!StallGate::alive(GetTickCount64(),guideExpires))
               check(E_ABORT,"expired or near expiry guide");
           liveEffect(assist);
           for(auto& kv:core->output.effects){
               auto& e=kv.second;
               if(!e.effect||!e.tx.due||e.tx.idle)continue;
               if(!StallGate::alive(GetTickCount64(),e.tx.expires))
                   check(E_ABORT,"expired or near expiry "+kv.first);
               liveEffect(e.effect);
           }
           if(!StallGate::alive(GetTickCount64(),guideExpires))
               check(E_ABORT,"expired or near expiry guide");
           // Preserve the original target, trajectory guards and total deadline.
           // Skip travel and restart dwell after missing observations.
           startup.last=now;startup.stable=-1;
           guideRenewal=now;
       }
       timing("guide recheck",now,50);
       guidePending=false;
   }
   if(changed)steady=false;
   if(steady)boundary("poll");
   refresh(desired);
   bool refreshAll=false;
   if(gate.pending){
       health();
       boundary("recheck status");
       leases(GetTickCount64());
       if(sample.playing!=expectedPlayback())check(E_ABORT,"effect not playing after stall");
       // A driver can retain playback flags while losing spring parameters.
       // Keep original lease deadlines. Never extend an unverified channel.
       auto gap=GetTickCount64()-gate.since;
       refreshAll=!gate.interval||gap>=250;
       if(refreshAll)for(auto& item:core->output.effects){
           item.second.dirty=true;
           item.second.tx.size=0;
       }
       if(!gate.interval||gap>=500)ramp=drivingRamp={}; // keep the slower post-stall ramp
       report=now+HealthIntervalMs;
   }
   if(!valid(limit,-1,1)||!valid(throttle,0,100)||!valid(clutch,0,100)||!valid(magnitude,0,opt.rpm*100)||!valid(period,5000,100000))check(E_INVALIDARG,"telemetry");
   if(opt.mode==2){
     if(waitingForRest){
        // No effect starts or device reopen while waiting. Never extend the deadline.
        if(GetTickCount64()>=recoveryEnd){
           guideAbort=true;
           check(E_ABORT,"recovery window elapsed before centring, stability resets "+
             std::to_string(restResets)+" peak axis delta "+std::to_string(peakRestDelta));
        }
        int delta=std::max(std::abs(sample.x-startup.watchX),std::abs(sample.y-startup.watchY));
        peakRestDelta=std::max(peakRestDelta,delta);
        if(delta>250){
           ++restResets;
           restingSince=now;startup.watchX=sample.x;startup.watchY=sample.y;
        }
        if(now-restingSince<500){
           if(now>=report){deviceHealth();report=now+120;}
           sample.phase=4;traffic.publish(GetTickCount64(),sample);++sample.updates;*data=sample;return 1;
        }
        if(retryNear && (startup.goal!=previousGoal || std::abs(sample.x-startup.goal)>2300 ||
              std::abs(sample.y-32767)>windowY(opt))){
            guideAbort=true;check(E_ABORT,"guide retry outside settling envelope");
        }
        timing("recovery sample",now,50);
        startup.begin(sample.x,sample.y,startup.goal,now,posUs);
        waitingForRest=false;
     }
     int phase=opt.assist?startup.sample(sample.x,sample.y,now,windowY(opt),posUs,
         sample.gain==opt.gain && !changed):0;
     if(phase==-3){
        guideAbort=true;
        check(E_ABORT,"guide overspeed dx "+std::to_string(sample.x-startup.watchX)+
          " dy "+std::to_string(sample.y-startup.watchY)+" in "+std::to_string(posUs-startup.watchUs)+" us"+
          " limit "+std::to_string(Startup::allowedTravel(posUs-startup.watchUs))+
          " phase "+std::to_string(startup.phase)+" guide "+std::to_string(now-startup.began)+" ms"+
          " xy "+std::to_string(sample.x)+","+std::to_string(sample.y)+
          " target "+std::to_string(startup.tx)+","+std::to_string(startup.ty)+
          " guide gain "+std::to_string(passive[3].desc.dwGain/100)+"%"+
          " support "+std::to_string(sample.gain)+"/"+std::to_string(opt.gain)+"%");
     }
     if(phase==-5 && assist && active && !retryNear && startup.nearStall(sample.x,sample.y,windowY(opt))){
        nearStall=true;previousGoal=startup.goal;
     }
     if(phase<0){guideAbort=true;check(E_ABORT,phase==-1?"guide timeout":phase==-2?"late guide sample":phase==-4?
        std::string("guide deviated - ")+startup.deviation+" phase "+std::to_string(startup.phase)+
        " xy "+std::to_string(sample.x)+","+std::to_string(sample.y)+
        " target "+std::to_string(startup.tx)+","+std::to_string(startup.ty)+
        " originX "+std::to_string(startup.origin)+" best "+std::to_string(startup.best)+
        " support "+std::to_string(sample.gain)+"/"+std::to_string(opt.gain)+"%":"guide stalled phase "+std::to_string(startup.phase)+
        " xy "+std::to_string(sample.x)+","+std::to_string(sample.y)+
        " target "+std::to_string(startup.tx)+","+std::to_string(startup.ty)+
        " requested gain "+std::to_string(passive[3].desc.dwGain/100)+"%");}
     if(assist&&sample.phase==3&&phase!=3&&phase!=0){
        guideAbort=true;check(E_ABORT,"lever left centre during handover xy "+
           std::to_string(sample.x)+","+std::to_string(sample.y)+" goal "+
           std::to_string(startup.goal)+",32767");
     }
     sample.phase=phase;
     if(phase){
        if(now>=report){deviceHealth();report=now+120;}
        if(!assist)check(E_ABORT,"missing guide effect");
        if(now>=nextGuide){
           timing("guide position",now,50);
           auto& g=passive[3];
           g.axes[0].lOffset=joystickPositionToFFBOffset(startup.tx);
           g.axes[1].lOffset=joystickPositionToFFBOffset(startup.ty);
           // Hold the guide through the dwell. Only release after verifying playback.
           DWORD guideGain=phase==3?std::min<DWORD>(g.desc.dwGain,opt.gain*100):startup.gain(now,opt.gain)*100;
           DWORD change=g.desc.dwGain!=guideGain?DIEP_GAIN:0;
           g.desc.dwGain=guideGain;
           check(timed(3,[&]{return assist->SetParameters(&g.desc,DIEP_TYPESPECIFICPARAMS|DIEP_NORESTART|change);}),"guide update");
           nextGuide=now+16;
        }
        if(now>=guideRenewal){
           timing("guide renewal",now,50);
           auto renewal=GetTickCount64();
           if(guideExpires&&renewal>=guideExpires)check(E_ABORT,"expired or near expiry guide");
           active=true;check(timed(4,[&]{return assist->Start(1,0);}),"guide start");
           guideExpires=renewal+GuideLifeMs;guideRenewal=renewal+GuideRefreshMs;
        }
        if(phase!=3){
           traffic.publish(GetTickCount64(),sample);++sample.updates;*data=sample;return 1;
        }
        if(!sample.gain)ramp.handoverTarget=opt.gain;
     }
     const bool handingOff=assist&&phase==0;
     if(handingOff){
        // Verify the two spring channels before giving up the guide slot.
        for(auto name:{"slotSpring","neutralSpring"}){
           auto& e=core->output.effects.at(name);
           DWORD state=0;
           if(!e.effect||!e.tx.due||FAILED(timed(6,[&]{return e.effect->GetEffectStatus(&state);}))||!(state&DIEGES_PLAYING)){
              guideAbort=true;check(E_ABORT,std::string("handover spring unavailable ")+name);
           }
        }
        retryNear=false;releaseAssist();guideRenewal=report=0;if(uncertain)check(E_ABORT,"guide stop");
        drivingRamp.handoverTarget=opt.gain;
     }
     if(!phase&&(handingOff||changed||!sample.gain)){
        createChannels();
        // Recheck the lever after resource work. Never carry a stale pre-arm position.
        timing("resource update",previous,100);
        auto fresh=GetTickCount64();poll();measured(fresh,"refresh axes");now=fresh;
        if(handingOff&&(std::abs(sample.y-32767)>windowY(opt)||std::abs(sample.x-startup.goal)>2300))
          check(E_ABORT,"lever moved while arming");
     }
   }
   if(opt.mode==2 && !sample.gain && sample.total<3)check(E_FAIL,"mechanical effects missing");
   sample.gain=opt.mode==2?ramp.next(opt.gain,now):opt.gain;
   // Preserve the existing soft start of detents, vibration and clutch effects.
   const int drivingGain=opt.mode==2&&!assist?drivingRamp.next(opt.gain,now):0;
   const Sample before=sample;
   JoystickValues pos{sample.x,sample.y};
   sample.neutral=opt.layout==SeqLayout?Sequential::neutral(sample.y,opt):core->pattern.isInNeutral(pos);
   if(assist){
      if(!sample.neutral){guideAbort=true;check(E_ABORT,"outside neutral during handover");}
      clutch=100;throttle=magnitude=0;
   }
   // Only widen fore/aft tolerance for two deep samples on the same side.
   // Core must independently confirm the same gear before any output.
   const int deep=32767*opt.depth*(100-opt.size)/10000;
   bool seated=opt.layout!=SeqLayout && ((gate.y<32767-deep && sample.y<32767-deep)||
                                        (gate.y>32767+deep && sample.y>32767+deep));
   if(gate.pending && !gate.unchanged(sample.x,sample.y,gate.gear,sample.neutral,seated))
       check(E_ABORT,"lever moved during stall");
   if(sample.neutral)seenNeutral=true;
   // An already-engaged gear is a starting position, not a new shift.
   core->lockAvailable=opt.mode==2&&opt.layout!=SeqLayout&&opt.retention>0&&
      !(sample.unavailable&64)&&core->output.effects.at("torqueSpring").effect!=nullptr;
   // Sequential has one lateral rail across both strokes and centre.
   // In H mode a confirmed gear identifies the rail and neutral clears it.
   int vibrationRail=0;
   if(opt.mode==2 && !assist && !(sample.unavailable&1)){
      if(opt.layout==SeqLayout)vibrationRail=SeqLayout;
      else if(!sample.neutral && !before.grind)vibrationRail=before.gear;
   }
   magnitude=vibrationLimiter.update(now,vibrationRail,sample.x,magnitude);
   // A protective cut bypasses the RPM timer. Never re-scale a cached value.
   const bool cutting=vibrationLimiter.percent<100 && magnitude<core->lastMag;
   // Coalesce steady engine parameter changes, never delay silence or onset.
   if(opt.mode==2 && magnitude>0 && core->lastMag>0 && now<nextRpm&&!cutting&&!changed&&!gate.pending){
      magnitude=core->lastMag;period=core->lastPeriod;
   }
   if(magnitude!=core->lastMag||period!=core->lastPeriod)nextRpm=now+20;
   sample.gear=core->tick(sample.x,sample.y,seenNeutral?clutch:100,magnitude,period,throttle,limit,now);
   if(gate.pending && !gate.accept(GetTickCount64(),sample.x,sample.y,sample.gear,sample.neutral,sample.playing,expectedPlayback(),seated))
       check(E_ABORT,"shift or status change during stall");
   sample.sourceSlot=core->pattern.sourceSlot;
   sample.crossPercent=SlotPattern::crossPercent;
   sample.ready=core->sequential.armed;sample.limit=opt.layout==SeqLayout?core->sequential.blocked:core->reverseStatus;
   sample.lockPercent=core->lockPercent;
   sample.exitTenths=core->exitTenths;sample.exitCap=core->exitCap;
   sample.grind=core->grinding;
   sample.buzz=opt.rpm?magnitude:0;sample.rumble=0;sample.wall=0;
   if(opt.mode==2){
     auto& m=core->output.effects;
     sample.rumble=((DIPERIODIC*)m.at("rumble").params->lpvTypeSpecificParams)->dwMagnitude;
     sample.wall=((DICONSTANTFORCE*)m.at("rumblePushback").params->lpvTypeSpecificParams)->lMagnitude;
   }
   if(opt.mode){
     if(now>=report){deviceHealth();report=now+HealthIntervalMs;}
     if(!gate.pending)effectHealth(now,false);
     const int state=int(core->manager.state());
     const bool smooth=steady&&!changed&&!gate.pending&&before.ready==sample.ready&&
        state==priorState&&priorClutch==clutch&&before.neutral==sample.neutral&&before.gear==sample.gear&&
        before.grind==sample.grind&&before.wall==sample.wall&&before.rumble==sample.rumble&&
        before.limit==sample.limit&&before.lockPercent==sample.lockPercent&&before.exitTenths==sample.exitTenths;
     priorClutch=clutch;priorState=state;
     boundary("status");
     if(gate.pending)leases(GetTickCount64());
     for(auto& item:core->output.effects){
       auto& e=item.second;
       if(!e.effect||(assist&&!support(item.first)))continue;
       int gain=support(item.first)?sample.gain:drivingGain;
       bool gainChanged=refreshAll||e.sentPercent!=gain;
       if(!e.dirty&&!gainChanged)continue;
       boundary("before set",&item.first);
       OutputFrame out(e.type,*e.params,gain);
       auto& params=out.params;
       e.sentPercent=gain;
       if(params.dwDuration==StallGate::transientUs){
           const bool silent=IsEqualGUID(e.type,GUID_Triangle)
               ? out.wave.dwMagnitude==0 && out.wave.lOffset==0
               : IsEqualGUID(e.type,GUID_ConstantForce) && out.push.lMagnitude==0;
           if(silent){
               if(e.tx.due){
                   checkChannel(e.effect->Stop(),"silence "+item.first);
                   int bit=effectBit(item.first);
                   if(sample.mask&bit)--sample.playing;
                   sample.mask&=~bit;sample.statusError&=~bit;sample.missing&=~bit;
                   e.tx={};
               }
               e.tx.idle=true;e.dirty=false;continue;
           }
           e.tx.idle=false;
       }
       const bool spring=item.first=="slotSpring"||item.first=="neutralSpring"||item.first=="detentSpring";
       const bool centreOnly=opt.layout==SeqLayout||item.first=="detentSpring";
       if(e.tx.same(params)||(smooth&&!gainChanged&&spring&&e.tx.nearSpring(params,centreOnly))){
           ++traffic.skipped;e.dirty=false;continue;
       }

       DWORD flags=e.flags|DIEP_TYPESPECIFICPARAMS|(refreshAll?DIEP_GAIN:0);
       auto stamp=GetTickCount64();
       HRESULT hr=timed(3,[&]{return e.effect->SetParameters(&params,flags);});
       if(FAILED(hr)&&(flags&DIEP_NORESTART)&&GetTickCount64()-previous<=50&&!lostAccess(hr)&&hr!=E_HANDLE)hr=timed(3,[&]{return e.effect->SetParameters(&params,flags&~DIEP_NORESTART);});
       measured(stamp,"update "+item.first);
       checkChannel(hr,"update "+item.first);e.tx.commit(params);e.dirty=false;
       boundary("set",&item.first);
     }
     if(!epoch)epoch=now;
     for(auto& item:core->output.effects){
        auto& e=item.second;
        if(!e.effect||(assist&&!support(item.first)))continue;
        unsigned index=phaseIndex(effectBit(item.first));
        if(e.tx.idle||now<e.tx.due)continue;
        boundary("before start",&item.first);
        if(gate.pending)leases(GetTickCount64());
        auto stamp=GetTickCount64();
        active=true;
        checkChannel(timed(4,[&]{return e.effect->Start(1,0);}),"start "+item.first);
        e.tx.started(now,index,epoch,e.params->dwDuration);
        measured(stamp,"start "+item.first);
        boundary("start",&item.first);
     }
   }
   if(opt.mode){
      boundary("completion");
      if(gate.pending)leases(GetTickCount64());
      if(refreshAll)++sample.refreshes;
      gate={false,0,sample.x,sample.y,sample.gear,sample.neutral};
      steady=sample.gain==opt.gain && drivingGain==opt.gain && active && !assist;
   }
   timing("driver tick",previous,100);
   sample.peakMs=std::max(sample.peakMs,int(GetTickCount64()-previous));
   traffic.publish(GetTickCount64(),sample);++sample.updates;*data=sample;return 1;
 }catch(const Recheck&){
    *data=sample;return 2; // discard all gear and force output from this tick
 }catch(...){closeDevice();return 0;}
}
