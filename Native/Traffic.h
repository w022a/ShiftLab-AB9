// Shift Lab 0.15, 14 December 2026. GPLv3.
// Only gain and type-specific data vary on these channels. Store the final
// device representation, never a pointer into the mutable force model.
#pragma once
#include "Stall.h"
struct Transmission {
 unsigned char payload[2*sizeof(DICONDITION)]{};
 DWORD size=0,gain=0;
 unsigned long long due=0,expires=0;
 bool same(const DIEFFECT& d) const {
    return size && size==d.cbTypeSpecificParams && gain==d.dwGain &&
       d.lpvTypeSpecificParams && !std::memcmp(payload,d.lpvTypeSpecificParams,size);
 }
 void commit(const DIEFFECT& d){
    size=0;
    if(!d.lpvTypeSpecificParams||d.cbTypeSpecificParams>sizeof payload)return;
    size=d.cbTypeSpecificParams;gain=d.dwGain;
    std::memcpy(payload,d.lpvTypeSpecificParams,size);
 }
 unsigned long long statusDue=0;
 // Compare against the last transmitted value, so gradual drift accumulates.
 bool nearSpring(const DIEFFECT& d) const {
    if(!size||size!=d.cbTypeSpecificParams||size>sizeof payload||
       size!=sizeof(DICONDITION)*d.cAxes||gain!=d.dwGain||!d.lpvTypeSpecificParams)return false;
    DICONDITION prior[2]{};std::memcpy(prior,payload,size);
    auto next=static_cast<const DICONDITION*>(d.lpvTypeSpecificParams);
    auto close=[](long a,long b){return a==b||(a&&b&&(a>0)==(b>0)&&std::abs(a-b)<=8);};
    for(DWORD i=0;i<d.cAxes;i++){
       const auto& a=prior[i];const auto& b=next[i];
       if(!close(a.lOffset,b.lOffset)||!close(a.lPositiveCoefficient,b.lPositiveCoefficient)||
          !close(a.lNegativeCoefficient,b.lNegativeCoefficient)||a.lDeadBand!=b.lDeadBand||
          a.dwPositiveSaturation!=b.dwPositiveSaturation||a.dwNegativeSaturation!=b.dwNegativeSaturation)return false;
    }
    return true;
 }
 static unsigned long long advance(unsigned long long deadline,unsigned long long now,unsigned interval){
    return deadline>now?deadline:deadline+((now-deadline)/interval+1)*interval;
 }
 // Fixed phases survive optional channel changes and missed deadlines.
 void started(unsigned long long now,unsigned index,unsigned long long epoch){
    const bool firstStart=due==0;
    const bool transient=index>=7;
    const unsigned interval=transient?400:1000;
    expires=now+(transient?StallGate::transientUs:StallGate::durationUs)/1000;
    unsigned phase=transient?25+50*(index-7):100*(index+1);
    due=advance(epoch+phase,now,interval);
    if(firstStart)statusDue=advance(epoch+50+100*index,now,1000);
 }
};
struct Traffic {
 unsigned long long since=0;
 int checks=0,polls=0,writes=0,starts=0,skipped=0,peak=0,kind=0;
 void latency(int op,int us){if(us>peak){peak=us;kind=op;}}
 template<class Report> void publish(unsigned long long now,Report& s){
    auto dt=now-since;
    if(dt<1000)return;
    auto rate=[dt](int n){return int((n*1000ULL+dt/2)/dt);};
    s.checkRate=rate(checks);s.pollRate=rate(polls);s.writeRate=rate(writes);s.startRate=rate(starts);
    s.skipRate=rate(skipped);s.callUs=peak;s.callKind=kind;
    *this={};since=now;
 }
};
