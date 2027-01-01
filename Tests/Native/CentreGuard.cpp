// GPL-3.0. Replay paired entries with and without a confirmed departure.
#define SIMULATE
#include "Core.h"
#include <cassert>
#include <iostream>

int main(){
 int pairs=0;
 for(int layout:{0,1,2,3,12,13,14}){
  const auto& slots=AllPatterns.at(layout).slot_numbers;
  for(size_t i=0;i<slots.size();i+=2){
   if(slots[i]<=0||slots[i+1]<=0)continue;
   ++pairs;
   for(int dir:{-1,1})for(int shape:{0,1,2,3})for(int side:{-1,1}){
    Options o{2,100,100,100,50,45,20,75,39,100,6};
    o.layout=layout;o.size=35;o.shape=shape;o.channel=38;o.longitudinal=30;
    o.damper=25;o.friction=15;o.grindRpm=1500;o.retention=50;o.load=40;
    Core reference(o);
    const Slot& seat=reference.pattern.slot_list.at(i+(dir>0));
    const int target=slots[i+(dir<0)];
    const int x=int(std::lround(reference.pattern.slotPositionAsJoystick(seat)));
    const double gap=reference.pattern.getSlotSpacingAsJoystick();
    if(x+side*.46*gap<0||x+side*.46*gap>65535)continue;
    // A confirmed seat biases only Dynamic. A 400 ms dwell clears it.
    auto run=[&](int pct,int depth,bool dwell=false){
     Core g(o);
     auto step=[&](int a,int b,int t){return g.tick(a,32767+b,100,0,20000,0,0,t);};
     step(x,0,0);
     assert(step(x,dir*31000,10)==seat.number);
     const int source=shape==3?int(i+(dir>0)):-1;
     assert(g.pattern.sourceSlot==source);
     assert(step(x,0,15)==0);
     if(dwell){
        step(x,0,414);
        assert(g.pattern.sourceSlot==source);
        step(x,0,415);
        assert(g.pattern.sourceSlot==-1);
     }
     const int a=x+int(side*gap*pct/100.);
     step(a,0,dwell?425:25);
     return step(a,-dir*depth*32767/100,dwell?510:110);
    };
    for(int pct:{15,32,38,46}){
        assert(run(pct,29)==0);
        assert(run(pct,29,true)==0);
    }
    assert(run(9,90,true)==target);
    // Two-column layouts have a narrower engagement window relative to spacing.
    assert(run(9,90)==target);
    if(slots.size()==4)assert(!run(15,90));
    else assert(run(15,90)==target);
    // At 32% the open divider blocks entry. A reverse-side wall
    // instead keeps the approach on the driving rail until push-through.
    const bool reverseEdge=(side<0 && i==2 && (layout==1||layout==2||layout==3)) ||
                           (side>0 && ((layout==12 && i==2)||(layout==13 && i==4)));
    assert(run(32,90)==(reverseEdge?target:0));
   }
  }
 }
 assert(pairs==17);
 std::cout<<"PASS all 17 forward pairs across 7 H geometries, both directions, all shapes, reachable sides, neutral dwell and capture\n";
}
