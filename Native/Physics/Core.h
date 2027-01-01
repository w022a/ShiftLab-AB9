// ShiftLab. GPL-3.0-or-later. DeviceInfo helpers adapted from BonusFFB by Ken Monteith.
#pragma once
#include <vector>
#include <string>
#include <utility>
#include <cmath>
#include <algorithm>
#include <map>
#include <cstring>
#ifdef SIMULATE
#include "FakeDI.h"
#else
#ifndef NOMINMAX
#define NOMINMAX
#endif
#define DIRECTINPUT_VERSION 0x0800
#include <windows.h>
#include <dinput.h>
#include <mmsystem.h>
#endif
#define JOY_MINPOINT 0
#define JOY_MIDPOINT 32767
#define JOY_MAXPOINT 65535
#define FFB_MINPOINT -10000
#define FFB_MIDPOINT 0
#define FFB_MAXPOINT 10000
#define FFB_MAX 10000
static DWORD AXES[2] = { DIJOFS_X, DIJOFS_Y };
static LONG FORWARDBACK[2] = { 1 , 0 };
double scaleRangeValue(double value, double range_min_val, double range_max_val) {
    double range_size = range_max_val - range_min_val;
    double offset_value = value - range_min_val;
    if (range_size == 0.0) {
        return 0.0;
    }
    double percentage = (offset_value / range_size);
    if (percentage < 0.0) percentage = 0.0;
    if (percentage > 1.0) percentage = 1.0;
    return percentage;
}
int joystickPositionToFFBOffset(int joystickValue) {
    return ((double(joystickValue) / 3.2767) - 10000);
}
struct JoystickValues {long lr,fb;};
#include "Traffic.h"
struct Entry {
 GUID type;
 DIEFFECT* params;
 DWORD flags=DIEP_TYPESPECIFICPARAMS;
 bool dirty=true;
 Transmission tx{};
 int sentPercent=0;
#if !defined(SIMULATE) || defined(SIMULATE_DRIVER)
 IDirectInputEffect* effect=nullptr;
#endif
};
struct DeviceInfo {
 std::map<std::string,Entry> effects;
 void addEffect(const std::string& name,Entry e){effects.emplace(name,e);}
 void updateEffect(const std::string& name){effects.at(name).dirty=true;}
};
struct DeviceConfiguration {
 DeviceInfo* joystick;
 JoystickValues joy{};
 JoystickValues getJoystickValues(){return joy;}
};
#include "SlotPattern.h"
#include "SlotGuard.h"
#include "HShifterStateManager.h"
#include "HShifterSynchroGuard.h"
#include "SlotPattern.inc"
#include "SlotGuard.inc"
#include "HShifterStateManager.inc"
#include "HShifterSynchroGuard.inc"
#include "Tuning.h"
#include "Sequential.h"
struct Core {
 Sequential sequential;Options config{};
 DeviceInfo output;
 DeviceConfiguration devices{&output};
 SlotPattern pattern;
 HShifterStateManager manager;
 SlotGuard guard;
 HShifterSynchroGuard synchro;
 bool grinding=false,entryArmed=false;
 // A confirmed gear can release outside neutral. Track the innermost
 // on-rail sample since release, separately from detent and button arming.
 const Slot* withdrawn=nullptr;
 int shallowest=0;
 bool retryGrind=false;
 void trackRetry(const Slot* prior,bool neutral,int clutch){
   const auto& joy=devices.joy;
   const Slot* here=pattern.isUnderSlot(joy);
   int distance=std::abs(int(joy.fb)-JOY_MIDPOINT);
   if(neutral||manager.button()||config.mode!=2||!grindOn){
      withdrawn=nullptr;retryGrind=false;return;
   }
   if(prior){
      withdrawn=prior;
      shallowest=distance;
      retryGrind=false;
   }
   if(!withdrawn)return;
   if(here!=withdrawn||manager.state()!=SlotState::SLOTTED){
      // Never accumulate travel on another rail or across a sideways jump.
      shallowest=-1;retryGrind=false;return;
   }
   if(clutch>=100||shallowest<0){
      shallowest=distance;retryGrind=false;return;
   }
   shallowest=std::min(shallowest,distance);
   const int margin=JOY_MIDPOINT*config.depth*3/10000;
   if(distance-shallowest>=margin)retryGrind=true;
 }
 int lastMag=-1,lastPeriod=-1;
 int retention=0,load=0,lockPercent=0;
 const Slot* engaged=nullptr;
 // Dedicated single-axis spring, patterned on BonusFFB HeavyTruckSynchroGuard.
 // The regular detent remains the sole owner of gear and button state.
 DIEFFECT torqueDesc{};
 DICONDITION torqueCondition{};
 void addTorqueSpring(){
   // Copy the Y axis and direction, but keep a timeout for telemetry-driven torque.
   torqueDesc=*output.effects.at("detentSpring").params;
   torqueDesc.dwDuration=StallGate::durationUs;
   torqueDesc.lpvTypeSpecificParams=&torqueCondition;
   output.addEffect("torqueSpring",{GUID_Spring,&torqueDesc,DIEP_TYPESPECIFICPARAMS|DIEP_NORESTART});
 }
 bool lockAvailable=true,released=false;
 int peak=0;
 unsigned long long seatedAt=0;
 int exitTenths=0,exitCap=0;
 int loadStrength(int throttle) const {return std::min(100,retention+load*throttle/100);}
 // Only a confirmed gear owns a rail. Leaving its half releases that constraint.
 void prepareExit(int clutch,int throttle,unsigned long long now){
   pattern.exitRadius=-1;
   pattern.heldSlot=manager.confirmedSlot();
   pattern.inhibitDetent=false;
   exitTenths=exitCap=0;
   const auto& joy=devices.joy;
   if(pattern.isInNeutral(joy)){pattern.heldSlot=nullptr;return;}
   // Only a confirmed gear gets extra withdrawal travel. Never extend into
   // neutral, carry it to a different rail, or widen initial engagement.
   const double base=config.depth*(100-config.size)/100.;
   const double limit=std::min(base,config.channel+5.);
   const double heldEdge=std::max(limit,base-.04*config.depth);
   if(pattern.heldSlot && pattern.heldSlot->isOrientationFwd()!=(joy.fb<JOY_MIDPOINT))pattern.heldSlot=nullptr;
   if(pattern.heldSlot)
      pattern.exitRadius=JOY_MIDPOINT*heldEdge/100.;
   if(!engaged||!retention||!lockAvailable)return;
   if(released||pattern.isUnderSlot(joy)!=engaged){
      pattern.inhibitDetent=true;
      return;
   }
   if(!manager.button()||now-seatedAt<250||clutch>=100)return;
   const double loadFraction=loadStrength(throttle)*(100-clutch)/10000.;
   const double edge=std::min(heldEdge,base-(base-limit)*loadFraction);
   pattern.exitRadius=JOY_MIDPOINT*edge/100.;
   if(!pattern.isInDetentZone(joy))return;
   exitTenths=int(std::lround(1000.*(1.-edge/config.depth)));
   exitCap=int(std::lround(config.resistance+(100-config.resistance)*loadFraction));
 }
 void applyY(int clutch,int throttle,unsigned long long now){
   auto& joy=devices.joy;
   const int distance=std::abs(int(joy.fb)-JOY_MIDPOINT);
   lockPercent=0;
   if(pattern.isInNeutral(joy)){
      engaged=nullptr;released=false;peak=0;
      if(config.mode==2 && config.longitudinal>0){
         // A stiffness floor on the existing Y axis. Smoothly release it
         // between half travel and the edge, with zero slope at both ends.
         const double t=scaleRangeValue(distance,pattern.neutralRadius()*.5,pattern.neutralRadius());
         const long k=std::lround(100.*config.longitudinal*(1.-t*t*(3.-2.*t)));
         auto& entry=output.effects.at("slotSpring");
         auto& y=static_cast<DICONDITION*>(entry.params->lpvTypeSpecificParams)[1];
         // The corner guide can have a displaced anchor. Compare restoring
         // demand at this position rather than comparing stiffness alone.
         const long pos=joystickPositionToFFBOffset(joy.fb);
         const long existing=std::abs(pos-y.lOffset)*y.lPositiveCoefficient;
         if(k>0 && !y.lDeadBand && (pos ? k*std::abs(pos)>existing : k>y.lPositiveCoefficient)){
            y={0,k,k,10000,10000,0};
            entry.dirty=true;
         }
      }
      return;
   }
   if(!retention||!lockAvailable){engaged=nullptr;released=false;return;}
   const Slot* here=pattern.isUnderSlot(joy);
   if(!manager.button()||!here){
      if(engaged)released=true;
      return;
   }
   if(released)return;
   const int depth=JOY_MIDPOINT*config.depth/100;
   const int travel=std::min(depth,distance);
   if(!engaged){engaged=here;seatedAt=now;peak=travel;}
   if(engaged!=here){released=true;return;}
   // Discard seating bounce and any motion while the clutch is clear.
   if(now-seatedAt<250||clutch>=100){peak=travel;return;}
   peak=std::max(peak,travel);
   const int moved=peak-travel;
   // No separate breakaway. The existing gear detector above controls
   // release. After the initial ramp, displacement increases spring force
   // up to the last in-gear sample, including on full-depth throws.
   const int quiet=depth/100;
   if(moved<=quiet)return;
   const double ramp=std::min(1.,double(moved-quiet)/std::max(1,depth*3/100-quiet));
   const int strength=loadStrength(throttle);
   lockPercent=int(std::lround(ramp*strength*(100-clutch)/100.));
 }
 void updateTorqueSpring(){
   if(!config.mode)return;
   // No preload. Mirror the withdrawal 1.3x beyond the seated reference.
   // Limit the target to the slot end, including on shorter throws.
   long offset=0;
   long k=-100L*lockPercent;
   if(k){
      const int withdrawal=std::max(0,peak-std::abs(int(devices.joy.fb)-JOY_MIDPOINT));
      const double anchor=peak+1.3*withdrawal;
      offset=std::min(100L * config.depth,std::lround(anchor*10000./JOY_MIDPOINT));
      if(devices.joy.fb<JOY_MIDPOINT)offset=-offset;
   }
   if(torqueCondition.lOffset==offset&&torqueCondition.lPositiveCoefficient==k)return;
   torqueCondition={offset,k,k,10000,10000,0};
   output.updateEffect("torqueSpring");
 }
 double home=0.5,homeColumn=0.5;
 int homeX() const {
   return int(std::lround(JOY_MAXPOINT*((1-pattern.width_scale)*pattern.left_offset+home*pattern.width_scale)));
 }
 void tune(Options o) {
   config=o;
   retention=o.mode==2?o.retention:0;load=o.load;
   pattern.setWidthScale(o.width); pattern.setDepthScale(o.depth); pattern.setLeftOffset(o.position);
   pattern.setGrindZoneScale(o.zone); pattern.setDetentZoneScale(o.size);
   // Match the original rounding radius at 100%, including the narrow-layout spacing cap.
   pattern.gateWidth=o.gateWidth;
   if(o.shape!=3){pattern.sourceSlot=-1;resting=false;}
   pattern.entranceShape=o.shape;
   pattern.channelPercent=o.channel;
   config.channel=int(std::lround(pattern.channelPercent));
   // Centre on the third/fourth rail.
   for(const Slot& slot:pattern.slot_list)if(slot.number==3){
      homeColumn=slot.position_pct_nominal;
      home=std::clamp(homeColumn+o.bias*.01,0.,1.);
      break;
   }
   guard.setNeutralSpringPosition(home); guard.setNeutralSpringStrength(o.centre);
   guard.setDetentSpringStrength(o.detent);
   synchro.configureGrind(o.grind,o.grindRpm);
   grindOn=o.grind>0;
 }
 bool grindOn=false;
 explicit Core(Options o) {
   pattern.setPattern(AllPatterns.at(o.layout==SeqLayout||o.layout==ClassicFiveR?0:o.layout));
   tune(o);
   manager.start(&devices,&pattern);
   guard.start(&devices,&pattern);
   synchro.start(&devices,&pattern);
   if(o.layout==SeqLayout)output.effects.at("neutralSpring").params->rgdwAxes=&AXES[1];
   else for(auto name:{"slotSpring","neutralSpring","detentSpring"})
       output.effects.at(name).flags=DIEP_TYPESPECIFICPARAMS;
   if(o.mode==2&&o.layout!=SeqLayout)addTorqueSpring();
   if(o.mode==2)return;
   if(!o.rpm) output.effects.erase("engineVibration");
   if(!o.grind){output.effects.erase("rumble");output.effects.erase("rumblePushback");}
 }
 static constexpr int SixR=13;
 // Direction from the forward gears towards a dedicated reverse column.
 int reverseSide() {
    if(pattern.hasSlotWall(SLOT_WALL_LEFT))return -1;
    return pattern.hasSlotWall(SLOT_WALL_RIGHT)&&pattern.slot_list[pattern.slot_list.size()-2].number==-1?1:0;
 }
 // A reverse entry is a sideways crossing in neutral. A fore/aft sweep
 // already resting against the wall cannot open the reverse lane by itself.
 bool insideNeutral=false,reverseLane=false,firstSample=true;
 // Briefly remember a driving gear on the adjacent inner rail. Require
 // an actual neutral crossing before accepting the diagonal continuation.
 bool fromInner=false,crossing=false;
 unsigned long long innerAt=0;
 bool reverseLocked=false, inhibitReverse=false;
 int reverseStatus=0;
 bool resting=false;
 int restX=0,restY=0;
 unsigned long long restStart=0;
 void trackEntrance(const Slot* seated,int x,int y,unsigned long long now){
    if(config.shape!=3)return;
    if(seated){
       pattern.sourceSlot=seated->number>0?int(seated-pattern.slot_list.data()):-1;
       resting=false;
    }else if(pattern.sourceSlot>=0){
       // A slow crossing is still a shift. Only reset after a stationary dwell
       // in the inner half of neutral, away from either loaded entrance.
       if(std::abs(y-JOY_MIDPOINT)>pattern.neutralRadius()*.5)resting=false;
       else if(!resting||std::abs(x-restX)>500||std::abs(y-restY)>500){
          resting=true;restX=x;restY=y;restStart=now;
       }else if(now>=restStart+400){
          pattern.sourceSlot=-1;resting=false;
       }
    }
 }
 int tick(int x,int y,int clutch,int magnitude,int period,int throttle=0,int limit=0,unsigned long long now=0) {
   if(config.layout==SeqLayout){
      if(output.effects.count("engineVibration")&&(magnitude!=lastMag||period!=lastPeriod)){
         synchro.engine(magnitude,period);lastMag=magnitude;lastPeriod=period;
      }
      return sequential.tick(output,config,x,y,limit);
   }
   // A rejected cross-slot move must never inherit a previous Y command.
   auto& slot=output.effects.at("slotSpring");
   static_cast<DICONDITION*>(slot.params->lpvTypeSpecificParams)[1]={};
   slot.dirty=true;
   const int physicalX=x;
   const Slot* outer=nullptr;
   double outward=0;
   if(config.layout==ClassicFiveR){
      // Use the same closed-slot response as the blank space above a dedicated R.
      // Keep a seated reverse until normal withdrawal. Reopen only in neutral.
      const bool neutral=pattern.isInNeutral({x,y});
      if(neutral || (limit==1 && manager.button()!=1))reverseLocked=limit==1;
      reverseStatus=reverseLocked?1:(limit==1?2:0);
      pattern.slot_list.back().number=reverseLocked?-1:0;
   }else if(int side=reverseSide()){
      const Slot* rim=pattern.getWallSlot(side<0?SLOT_WALL_LEFT:SLOT_WALL_RIGHT);
      const int edge=int(std::lround(pattern.slotPositionAsJoystick(*rim)));
      const bool want=limit==1;
      const bool neutral=pattern.isInNeutral({x,y});
      // Do not reinterpret an occupied reverse gate.
      if(neutral && side*(x-edge)<=pattern.getSlotSpacingAsJoystick()*.02){
         reverseLocked=want;
         inhibitReverse=false;
      }
      if(want && !reverseLocked && manager.button()!=1)inhibitReverse=true;
      reverseStatus=reverseLocked?1:(want||inhibitReverse?2:0);
      const double gap=pattern.getSlotSpacingAsJoystick();
      outward=side*(physicalX-edge)/gap;
      const bool allowed=!reverseLocked&&!inhibitReverse;
      const bool seatedR=manager.button()==1;
      const bool blank=side*(JOY_MIDPOINT-y)>pattern.neutralRadius();
      const Slot* previous=manager.confirmedSlot();
      if(previous){
         fromInner=previous->number>0 && previous->isOrientationFwd()==(side<0) &&
            std::abs(pattern.slotPositionAsJoystick(*previous)-(edge-side*gap))<1;
         innerAt=now;
         crossing=false;
      }
      if(neutral){
         crossing=fromInner && now>=innerAt && now-innerAt<=450;
      }else if(crossing && !blank){
         crossing=fromInner=false;
      }
      // The unused half has no gear to select. Continue the diagonal on
      // the driving rail, leaving the physical X and the usual detent intact.
      const bool diagonal=crossing && side*(JOY_MIDPOINT-y)>0;
      // Preserve the existing cold-start adoption of an occupied reverse.
      if(firstSample && allowed && outward>=.80 && !blank)reverseLane=true;
      firstSample=false;
      if(neutral){
         pattern.blockedColumn=false;
         if(outward<=.50)reverseLane=false;
         else if(insideNeutral && outward>=.60)reverseLane=true;
      }
      insideNeutral=neutral && (outward<=.30 || (insideNeutral && outward<.60));
      // An intentional reverse stroke must never resolve as a driving gear.
      // A missed forward stroke may slide back into the actual forward slot.
      if(!neutral && !manager.confirmedSlot()){
         if(!diagonal && (outward>=.80 || (reverseLane && outward>=.50)) &&
            !(reverseLane && allowed && !blank))pattern.blockedColumn=true;
         if(blank && std::abs(physicalX-edge)<=pattern.roundingFactorAsJoystick()){
            pattern.blockedColumn=false;
            reverseLane=false;
         }
      }
      const bool driving=diagonal || !reverseLane || blank || !allowed;
      if(driving && outward>=0 && (!seatedR||neutral)){
         // Physical X sets the spring. The edge sets the ordinary slot geometry,
         // including the mouth in neutral and the whole withdrawal stroke.
         if(!pattern.blockedColumn && (!manager.confirmedSlot()||neutral))x=edge;
         if(neutral || !manager.confirmedSlot() ||
            std::abs(pattern.slotPositionAsJoystick(*manager.confirmedSlot())-edge)<1)outer=rim;
      }
   }
   devices.joy={x,y};
   prepareExit(clutch,throttle,now);
   // Mirror the torque lock geometry on entry. Delay spring capture
   // and the button together, then restore ordinary withdrawal hysteresis.
   const auto& joy=devices.joy;
   const bool neutral=pattern.isInNeutral(joy);
   if(neutral)entryArmed=true;
   const bool resisting=entryArmed&&!neutral&&config.mode==2&&grindOn&&clutch<100&&
       !pattern.heldSlot&&!engaged&&!pattern.inhibitDetent&&pattern.isUnderSlot(joy);
   const double capture=config.depth*(1.-config.size/300.);
   if(resisting)pattern.exitRadius=JOY_MIDPOINT*capture/100.;
   const Slot* prior=manager.confirmedSlot();
   manager.update();
   trackEntrance(manager.confirmedSlot(),x,y,now);
   trackRetry(prior,neutral,clutch);
   if(manager.button()){
      entryArmed=false;
      if(resisting)pattern.exitRadius=-1;
   }
   guard.updateSlotGuardState(manager.state());
   // Calculate the resistance cap for this sample only.
   int cap=exitTenths&&manager.button()?exitCap:config.resistance;
   if(resisting&&!manager.button()&&manager.state()==SlotState::SLOTTED&&pattern.isInGrindZone(joy)){
      double travel=std::abs(y-JOY_MIDPOINT)*100./JOY_MIDPOINT;
      double t=std::clamp((travel-config.zone)/(capture-config.zone),0.,1.);
      cap+=int(std::lround((100-cap)*t*(100-clutch)/100.));
   }
   guard.updateSlotGuardEffects(physicalX,cap);
   // One continuous lateral condition. Keep identical coefficients, saturation
   // and target through detent, neutral and the opposite gear. Master gain
   // and DirectInput limits are applied to the result by OutputFrame.
   if(outer){
      const double centre=pattern.slotPositionAsFFBOffset(*outer);
      const double delta=joystickPositionToFFBOffset(physicalX)-centre;
      auto &axis=static_cast<DICONDITION*>(slot.params->lpvTypeSpecificParams)[0];
      // Steeper initial response, converging to the previous maximum at
      // the normal push-through point. Never add a second force effect.
      const double factor=1.3+std::max(0.,1.-outward/.60);
      axis={std::lround(centre-factor*delta),10000,10000,10000,10000,0};
   }
   guard.updateNeutralSpring(physicalX,manager.confirmedSlot()!=nullptr||pattern.blockedColumn,
                             outer?std::max(0.,1.-outward/.30):1.);
   applyY(clutch,throttle,now);
   updateTorqueSpring();
   if(output.effects.count("rumble")){
     auto contact=manager.grinding();
     // Feedback only. Do not clear the torque latch or re-issue a gear.
     if(withdrawn){
        contact=retryGrind&&pattern.isInGrindZone(joy)
             ? (withdrawn->isOrientationFwd()?GrindingState::GRINDING_FWD:GrindingState::GRINDING_BACK)
             : GrindingState::OFF;
     }
     grinding=grindOn && clutch<100 && !manager.button() && contact!=GrindingState::OFF && (!engaged||retryGrind);
     synchro.updateGrind(grinding?contact:GrindingState::OFF,clutch);
   }
   if(output.effects.count("engineVibration") && (magnitude!=lastMag || period!=lastPeriod)){
      synchro.engine(magnitude,period);
      lastMag=magnitude; lastPeriod=period;
   }
   int n=manager.button();
   if(n==1 && (reverseLocked||inhibitReverse))return 0;
   return n==0?0:n==1?-1:n-1;
 }
};
