#define SIMULATE
#include "../Native/Core.h"
#include <iostream>
#include <cassert>
int main(){
 int strokes=0, recover=0;
 for(int layout:{1,2,3,12,13})for(int lock:{0,1})for(int width:{60,90,100})
 for(int shape:{0,1,2,3})for(int gate:{80,100,120})for(int pct:{4,15,30,40,55,70}){
  Options a{2,100,width,90,50,35,20,75,45,100,30};
  a.layout=layout;a.size=35;a.channel=35;a.manualChannel=1;a.shape=shape;
  a.retention=40;a.load=30;a.gateWidth=gate;
  Core c(a);
  int side=c.reverseSide(),time=0;
  auto col=[&](int i){return int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list.at(i))));};
  int i=side>0?int(c.pattern.slot_list.size())-4:2;
  const int edge=col(i),r=col(i+side*2),x=edge+std::lround((r-edge)*pct*.01);
  int high=c.pattern.slot_list[i].number,low=c.pattern.slot_list[i+1].number;
  auto go=[&](int px,int py){return c.tick(px,py,100,0,20000,0,lock,time+=4);};
  auto rail=(DICONDITION*)c.output.effects.at("slotSpring").params->lpvTypeSpecificParams;
  assert(!go(edge,32767));assert(go(edge,5000)==high);
  assert(go(x,5000)==high);auto ref=rail[0];
  for(int dir:{1,-1}){
   for(int d=-27500;d<=27500;d+=500){
    int gear=go(x,32767+dir*d);
    assert(gear>=0);
    if(d==27500)assert(gear==(dir==1?low:high));
    assert(rail[0].lOffset==ref.lOffset && rail[0].lPositiveCoefficient==10000 &&
      rail[0].lNegativeCoefficient==10000 && rail[0].dwPositiveSaturation==10000 &&
      rail[0].dwNegativeSaturation==10000 && !rail[0].lDeadBand);
   }
   ++strokes;
  }
  if(lock){int attempt=edge+std::lround(.70*(r-edge));assert(!go(edge,32767));assert(!go(attempt,32767));assert(!go(attempt,32767+side*28000));assert(!go(edge,32767+side*28000));}
  assert(!go(edge,32767));assert(!go(r,32767));assert(go(r,32767+side*28000)==(lock?0:-1));
  if(lock)assert(!go(edge,32767+side*28000));
  assert(!go(edge,32767));
  if(layout==13 && width==90){
    int fourth=col(3);assert(!go(fourth,32767));assert(go(fourth,60000)==4);
    assert(!go(fourth,32767));assert(!go(48000,27000));assert(!go(53469,18892));
    assert(!go(42768,19218));assert(go(42768,7357)==5);
    assert(!go(edge,32767));assert(!go(r,32767));assert(!go(65535,7357));
    assert(!go(42768,19218));assert(go(42768,7357)==5);++recover;
  }
 }
 std::cout<<"PASS "<<strokes<<" bidirectional strokes and "<<recover<<" pairs of screenshot paths, including overshoot and realignment\n";
}
