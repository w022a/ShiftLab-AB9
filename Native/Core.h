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
#define JOY_QUARTERPOINT 16384
#define JOY_THREEQUARTERPOINT 49152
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
struct JoystickValues {long lr,fb;double lr_pct,fb_pct;};
struct PedalValues {long clutch=65535;};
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
 PedalValues pedals{};
 JoystickValues getJoystickValues(){return joy;}
 PedalValues getPedalValues(){return pedals;}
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
 // on-rail sample since release, separately from detent and key arming.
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
 int longitudinal=0,retention=0,load=0,lockPercent=0;
 const Slot* engaged=nullptr;
 // Dedicated single-axis spring, patterned on BonusFFB HeavyTruckSynchroGuard.
 // The regular detent remains the sole owner of gear and key state.
 DIEFFECT torqueDesc{};
 DICONDITION torqueCondition{};
 void addTorqueSpring(){
   // Match the established Y detent axis, direction, and finite lifetime.
   torqueDesc=*output.effects.at("detentSpring").params;
   torqueDesc.lpvTypeSpecificParams=&torqueCondition;
   output.addEffect("torqueSpring",{GUID_Spring,&torqueDesc,DIEP_TYPESPECIFICPARAMS|DIEP_NORESTART});
 }
 bool lockAvailable=true,released=false;
 int peak=0;
 unsigned long long seatedAt=0;
 int exitTenths=0,exitCap=0;
 int loadStrength(int throttle) const {return std::min(100,retention+load*throttle/100);}
 // Widen withdrawal only for the previous tick's
 // confirmed gear, never a new gate, an unseated lever or neutral.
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
   if(pattern.heldSlot&&pattern.isUnderSlot(joy)==pattern.heldSlot)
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
      auto& entry=output.effects.at("slotSpring");
      auto& axis=static_cast<DICONDITION*>(entry.params->lpvTypeSpecificParams)[1];
      const double radius=pattern.neutralRadius();
      int k=int(longitudinal*100*(1-scaleRangeValue(distance,radius*.60,radius)));
      if(k>0&&k>axis.lPositiveCoefficient){
         axis={0,k,k,10000,10000,0};entry.dirty=true;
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
   // At full slot depth the anchor must stop at the DirectInput boundary.
   long offset=0;
   long k=-100L*lockPercent;
   if(k){
      const int withdrawal=std::max(0,peak-std::abs(int(devices.joy.fb)-JOY_MIDPOINT));
      const double anchor=peak+1.3*withdrawal;
      offset=std::min(10000L,std::lround(anchor*10000./JOY_MIDPOINT));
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
   longitudinal=o.longitudinal;retention=o.mode==2?o.retention:0;load=o.load;pattern.channelPercent=o.channel;
   pattern.setWidthScale(o.width); pattern.setDepthScale(o.depth); pattern.setLeftOffset(o.position);
   pattern.setGrindZoneScale(o.zone); pattern.setDetentZoneScale(o.size);
   pattern.shape=o.shape;
   // Third also defines home on dogleg layouts where fourth is in a different column.
   for(const Slot& slot:pattern.slot_list)if(slot.number==3){
      homeColumn=slot.position_pct_nominal;
      home=std::clamp(homeColumn+o.bias*.01,0.,1.);
      break;
   }
   guard.setNeutralSpringPosition(home); guard.setNeutralSpringStrength(o.centre);
   guard.setMechanicalResistance(o.resistance); guard.setDetentSpringStrength(o.detent);
   synchro.setGrindEffectStrength(o.grind);synchro.updateGrindEffectRPM(o.grindRpm);
   grindOn=o.grind>0;
 }
 // Force guidance only. A recently seated forward gear and an observed neutral
 // crossing are required. Forget the approach on a sweep to another rail.
 const Slot* departure=nullptr;
 unsigned long long lastSeated=0;
 bool crossedCentre=false;
 int lastX=0;
 void straightApproach(unsigned long long now,bool neutral){
   const int previousX=lastX;
   lastX=devices.joy.lr;
   if(config.mode!=2){departure=nullptr;return;}
   if(auto seated=manager.confirmedSlot()){
      departure=seated->number>0?seated:nullptr;
      lastSeated=now;crossedCentre=false;return;
   }
   if(!departure)return;
   const auto& joy=devices.joy;
   const double gap=pattern.getSlotSpacingAsJoystick();
   const double delta=joy.lr-pattern.slotPositionAsJoystick(*departure);
   if(now-lastSeated>=450||gap<=0||std::abs(delta)>=gap*.45){
      departure=nullptr;return;
   }
   crossedCentre|=neutral;
   if(!crossedCentre)return;
   const Slot* target=pattern.getNearestSlot(joy);
   if(!target||target->number<=0||std::abs(target->number-departure->number)!=1||
      target->position_pct_nominal!=departure->position_pct_nominal)return;
   const double y=std::abs(int(joy.fb)-JOY_MIDPOINT);
   const double radius=pattern.neutralRadius();
   const double span=std::min(.20*JOY_MIDPOINT,pattern.captureRadius()-radius);
   if(span<=0||radius<=0||y>=radius+span)return;
   // The outer band helps steer the hand. The ordinary slot test still
   // decides whether the lever can continue, grind or engage.
   // Home is the untrimmed neutral rail. Use a lighter hand elsewhere
   // so the neutral spring can still take the lever across columns.
   const bool primary=target->position_pct_nominal==homeColumn;
   if(!primary||config.shape<2){
      const int wall=delta>0?SLOT_WALL_RIGHT:SLOT_WALL_LEFT;
      if(pattern.hasSlotWall(wall)&&pattern.getWallSlot(wall)->position_pct_nominal==target->position_pct_nominal)return;
   }
   static constexpr double edges[]={.30,.32,.335,.375};
   static constexpr double cornerRelief[]={0.,.25,.45,.70};
   const double edge=edges[config.shape];
   const double x=std::abs(delta)/gap;
   if(x>=edge)return;
   auto ease=[](double v){v=std::clamp(v,0.,1.);return v*v*(3.-2.*v);};
   // Fade outer guidance as the hand leaves the rail. A small transition
   // avoids switching the extra force on/off with a single count of noise.
   const double outward=(delta>0?1.:-1.)*(lastX-previousX);
   const double lateral=primary?ease((edge-x)/(edge-.20)):
      .5*ease((edge-x)/(edge-.10))*(1.-ease(outward/(gap*.0025)));
   const double approach=ease((y/radius-.25)/.75);
   const double fade=1.-ease((y-radius)/span);
   const double mix=lateral*approach*fade;
   if(mix<=0)return;
   auto axes=static_cast<DICONDITION*>(output.effects.at("slotSpring").params->lpvTypeSpecificParams);
   auto& side=axes[0];auto& forward=axes[1];
   const double centre=pattern.slotPositionAsFFBOffset(*target);
   const long rail=long(centre-1.3*(joystickPositionToFFBOffset(joy.lr)-centre));
   const long k=side.lPositiveCoefficient;
   const long guided=k+std::lround((FFB_MAX-k)*mix);
   if(guided>k){
      side.lOffset=rail;
      side.lPositiveCoefficient=side.lNegativeCoefficient=guided;
   }
   // Let the wall return smoothly beyond the lip when still off-rail.
   // Never weaken pushback inside an accepted slot.
   if(neutral||manager.state()==SlotState::NEUTRAL){
      const double relief=cornerRelief[config.shape]*lateral*ease(y/(radius*.65))*fade;
      forward.lPositiveCoefficient=forward.lNegativeCoefficient=
         std::lround(forward.lPositiveCoefficient*(1.-relief));
   }
 }
 bool grindOn=false;
 explicit Core(Options o) {
   pattern.setPattern(AllPatterns.at(o.layout==SeqLayout||o.layout==ClassicFiveR?0:o.layout).name);
   tune(o);
   manager.start(&devices,&pattern);
   guard.start(&devices,&pattern);
   synchro.start(&devices,&pattern);
   if(o.layout==SeqLayout)output.effects.at("neutralSpring").params->rgdwAxes=&AXES[1];
   if(o.mode==2&&o.layout!=SeqLayout)addTorqueSpring();
   if(o.mode==2)return;
   if(!o.rpm) output.effects.erase("engineVibration");
   if(!o.grind){output.effects.erase("rumble");output.effects.erase("rumblePushback");}
 }
 // Only a dedicated right reverse column has a closed slot above R.
 static constexpr int SixR=13;
 bool dedicatedReverse() const {
    return pattern.slot_list.back().number==0 && pattern.slot_list[pattern.slot_list.size()-2].number==-1;
 }
 bool reverseLocked=false, inhibitReverse=false, outerRail=false;
 int reverseStatus=0;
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
   if(config.layout==ClassicFiveR){
      // Use the same closed-slot response as the blank space above a dedicated R.
      // Keep a seated reverse until normal withdrawal. Reopen only in neutral.
      const bool neutral=pattern.isInNeutral({x,y,x/65535.,y/65535.});
      if(neutral || (limit==1 && manager.button()!=1))reverseLocked=limit==1;
      reverseStatus=reverseLocked?1:(limit==1?2:0);
      pattern.slot_list.back().number=reverseLocked?-1:0;
   }else if(dedicatedReverse()){
      const int edge=int(std::lround(pattern.slotPositionAsJoystick(*pattern.getWallSlot(SLOT_WALL_RIGHT))));
      const bool want=limit==1;
      const bool neutral=pattern.isInNeutral({x,y,x/65535.,y/65535.});
      // Do not reinterpret an occupied reverse gate.
      if(neutral && x<=edge+pattern.getSlotSpacingAsJoystick()*.02){
         reverseLocked=want;
         inhibitReverse=false;
      }
      if(want && !reverseLocked && manager.button()!=1)inhibitReverse=true;
      reverseStatus=reverseLocked?1:(want||inhibitReverse?2:0);
      // Protect either forward gear beside the divider after seating.
      // Preserve the actual X for the spring and monitor. Release at neutral.
      const Slot* seated=manager.confirmedSlot();
      const Slot* outer=&pattern.slot_list[pattern.slot_list.size()-(y<JOY_MIDPOINT?4:3)];
      outerRail=!neutral && (seated==outer || (outerRail&&x>edge));
      if((reverseLocked||outerRail)&&!neutral)x=std::min(x,edge);
   }
   devices.joy={x,y,x/65535.,y/65535.};
   prepareExit(clutch,throttle,now);
   // Mirror the torque lock geometry on entry. Delay spring capture
   // and the key together, then restore ordinary withdrawal hysteresis.
   const auto& joy=devices.joy;
   const bool neutral=pattern.isInNeutral(joy);
   if(neutral)entryArmed=true;
   const bool resisting=entryArmed&&!neutral&&config.mode==2&&grindOn&&clutch<100&&
       !pattern.heldSlot&&!engaged&&!pattern.inhibitDetent&&pattern.isUnderSlot(joy);
   const double capture=config.depth*(1.-config.size/300.);
   if(resisting)pattern.exitRadius=JOY_MIDPOINT*capture/100.;
   const Slot* prior=manager.confirmedSlot();
   manager.update();
   trackRetry(prior,neutral,clutch);
   if(manager.button()){
      entryArmed=false;
      if(resisting)pattern.exitRadius=-1;
   }
   guard.updateSlotGuardState(manager.state());
   // SlotGuard uses this cap only for this detent. Restore ordinary drag
   // immediately, including the first sample outside the exit boundary.
   int cap=exitTenths&&manager.button()?exitCap:config.resistance;
   if(resisting&&!manager.button()&&manager.state()==SlotState::SLOTTED&&pattern.isInGrindZone(joy)){
      double travel=std::abs(y-JOY_MIDPOINT)*100./JOY_MIDPOINT;
      double t=std::clamp((travel-config.zone)/(capture-config.zone),0.,1.);
      cap+=int(std::lround((100-cap)*t*(100-clutch)/100.));
   }
   guard.setMechanicalResistance(cap);
   guard.updateSlotGuardEffects(physicalX,outerRail);
   guard.setMechanicalResistance(config.resistance);
   straightApproach(now,neutral);
   applyY(clutch,throttle,now);
   updateTorqueSpring();
   if(output.effects.count("rumble")){
     devices.pedals.clutch=clutch*65535/100;
     auto contact=manager.grinding();
     // Feedback only. Do not clear the torque latch or re-issue a gear.
     if(withdrawn){
        contact=retryGrind&&pattern.isInGrindZone(joy)
             ? (withdrawn->isOrientationFwd()?GrindingState::GRINDING_FWD:GrindingState::GRINDING_BACK)
             : GrindingState::OFF;
     }
     grinding=grindOn && clutch<100 && !manager.button() && contact!=GrindingState::OFF && (!engaged||retryGrind);
     synchro.grindingStateChanged(grinding?contact:GrindingState::OFF);
     synchro.setRumbleRPM();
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
