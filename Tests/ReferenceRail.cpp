// Build against both native revisions and compare the two outputs byte for byte.
// The simulated hand prescribes both axes. Check forces as well as selected gear.
#define SIMULATE
#include "Core.h"
#include <iostream>
#include <cassert>
int main(){
 for(int layout:{0,13,14})for(int shape:{2,3})for(int dir:{-1,1})
 for(int delay:{3,5,10})for(int duration:{80,120,200,400})
 for(int bias:{-38,-32,-23,-15,0,15,23,32,38})for(int clutch:{0,100}){
    Options o{2,100,100,100,50,45,20,75,39,100,6};
    o.layout=layout;o.size=35;o.shape=shape;o.channel=38;o.longitudinal=30;
    o.damper=25;o.friction=15;o.grindRpm=1500;o.retention=50;o.load=40;
    Core g(o);
    int x=g.homeX();
    g.tick(x,32767,100,0,20000,0,1,0);
    assert(g.tick(x,32767+dir*32767,100,0,20000,0,1,5)==(dir>0?4:3));
    for(int t=0;t<=duration+50;t+=delay){
       double u=std::min(1.,double(t)/duration);
       int y=32767+int(dir*32767*(1.-2*u*u*(3-2*u)));
       int dx=int(g.pattern.getSlotSpacingAsJoystick()*bias*.01*std::sin(3.141592653589793*u));
       int gear=g.tick(x+dx,y,clutch,0,20000,0,1,t+10);
       std::cout<<gear<<' '<<g.grinding;
       for(auto name:{"slotSpring","neutralSpring","detentSpring","torqueSpring"}){
          auto e=g.output.effects.at(name).params;
          auto d=static_cast<DICONDITION*>(e->lpvTypeSpecificParams);
          for(unsigned j=0;j<e->cAxes;j++)std::cout<<' '<<d[j].lOffset<<' '<<d[j].lPositiveCoefficient<<' '<<d[j].lNegativeCoefficient<<' '<<d[j].dwPositiveSaturation<<' '<<d[j].dwNegativeSaturation<<' '<<d[j].lDeadBand;
       }
       std::cout<<'\n';
    }
 }
}
