// GPL-3.0. Replay paired entries with and without a confirmed departure.
#define SIMULATE
#include "Core.h"
#include <cassert>
#include <iostream>
struct Result {long x,y;int gear;};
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
    const bool home=seat.number==3||target==3;
    const bool wall=(side<0&&i==2&&AllPatterns.at(layout).wall_flags==SLOT_WALL_LEFT)||
       (side>0&&i+4==slots.size()&&AllPatterns.at(layout).wall_flags==SLOT_WALL_RIGHT);
    auto run=[&](int pct,int depth,int elapsed,bool sweep=false,bool moving=false){
     Core g(o);
     auto step=[&](int a,int b,int t){return g.tick(a,32767+b,100,0,20000,0,0,t);};
     step(x,0,0);
     if(elapsed>0)assert(step(x,dir*31000,10)==seat.number);
     int offset=int(side*gap*pct/100.);
     step(x,0,15);
     if(sweep)step(x+int(side*.46*gap),0,20);
     if(!moving)step(x+offset,0,25);
     int gear=step(x+offset,-dir*depth*32767/100,10+elapsed);
     auto d=static_cast<DICONDITION*>(g.output.effects.at("slotSpring").params->lpvTypeSpecificParams);
     return Result{d[0].lPositiveCoefficient,d[1].lPositiveCoefficient,gear};
    };
    for(int pct:{15,32,38,46}){
      auto base=run(pct,29,0);
      auto same=[&](Result a){assert(a.x==base.x&&a.y==base.y&&a.gear==base.gear);};
      same(run(pct,29,450));same(run(pct,29,100,true));
      if(!home)same(run(pct,29,90,false,true));
      auto r=run(pct,29,90);
      if(pct>=38||(wall&&(!home||shape<2))||(shape==0&&pct>=30))same(r);
      else if(pct==15||shape>=2){
        assert((r.x>base.x||(wall&&base.x==10000&&r.x==10000))&&!r.gear);
        // Guidance may relieve a divider but must not add resistance.
        assert(r.y<=base.y);
        if(layout==13&&pct==15)assert(r.y==base.y && r.y<=o.longitudinal*100);
      }
    }
    // Guidance still softens a genuine divider just beyond neutral.
    if(layout==13&&home&&shape>=2){
       auto wall=run(32,39,0),approach=run(32,39,90);
       assert(wall.y==10000&&approach.y>0&&approach.y<wall.y);
    }
    // Two-column layouts have a narrower engagement window relative to spacing.
    assert(run(9,90,110).gear==target);
    if(slots.size()==4)assert(!run(15,90,110).gear);
    else assert(run(15,90,110).gear==target);
    if(layout==13||layout==14)assert(!run(32,90,110).gear);
   }
  }
 }
 assert(pairs==17);
 std::cout<<"PASS all 17 forward pairs across 7 H geometries, both directions, all shapes, reachable sides, expiry, sweep, walls and capture\n";
}
