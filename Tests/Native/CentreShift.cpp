// Offline, imposed path. Repeat against each version with the include paths in BUILD.md.
#define SIMULATE
#include "Core.h"
#include <cassert>
#include <iostream>
int main(){
 for(int delay:{1,2,3,4,5,8,10}){
   int hit=0,points=0,peak=0;
   for(int phase=0;phase<delay;phase++){
    Options o{2,100,100,100,50,45,20,75,39,100,6};
    o.layout=13;o.size=35;o.shape=3;o.channel=38;o.longitudinal=30;
    o.damper=25;o.friction=15;o.grindRpm=1500;o.retention=50;o.load=40;
    Core g(o);
    g.tick(21845,32767,100,0,20000,0,1,0);
    assert(g.tick(21845,65534,100,0,20000,0,1,5)==4);
    int gear=0;
    for(int t=phase;t<=130;t+=delay){
      double u=std::min(1.,t/100.),y=1-2*u*u*(3-2*u);
      int x=21845-int(std::lround(65535*11./224*std::clamp((.2-y)/.35,0.,1.)));
      gear=g.tick(x,int(std::lround(32767*(1+y))),100,0,20000,0,1,10+t);
      if(y<=-.20&&y>=-.38){
        ++points;
        auto d=static_cast<DICONDITION*>(g.output.effects.at("slotSpring").params->lpvTypeSpecificParams);
        peak=std::max(peak,int(d[1].lPositiveCoefficient));
      }
    }
    hit+=gear==3;
   }
   std::cout<<delay<<" ms, samples in approach per shift "<<double(points)/delay<<", peak slot Y coefficient "<<peak<<", third "<<hit<<"/"<<delay<<"\n";
   assert(hit==delay);
 }
}
