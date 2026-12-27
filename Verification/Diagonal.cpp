#define SIMULATE
#include "../Native/Core.h"
#include <iostream>
#include <cassert>
int main(){
int count=0;for(int shape:{0,1,2,3})for(int id:{13,3,12,1,2})for(int lock:{0,1})for(int dx:{-3,-1,0,1,3,1000,6000,20000}){
 Options a{2,100,90,90,50,35,20,50,45,100,30};a.layout=id;a.channel=35;a.size=35;a.shape=shape;a.retention=60;
 Core c(a);int side=c.reverseSide(),t=0;
 auto go=[&](int x,int y){return c.tick(x,y,100,0,20000,0,lock,t+=4);};
 auto col=[&](int i){return int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list[i])));};
 int i=side>0?int(c.pattern.slot_list.size())-4:2,edge=col(i),src=col(i-side*2);
 auto p=(DICONDITION*)c.output.effects.at("slotSpring").params->lpvTypeSpecificParams;
 int x=edge+side*(int(std::ceil(.60*c.pattern.getSlotSpacingAsJoystick()))+dx);
 x=std::clamp(x,0,65535);
 go(src,32767);assert(go(src,32767+side*28000)>0);go(src,32767+side*6000);go(edge,32767);
 go(x,32767-side*8700);go(x,32767-side*13549);long k=p[1].lPositiveCoefficient;
 int g=go(x,32767-side*25410),back=go(edge,32767-side*25410);
 int target=c.pattern.slot_list[i+(side<0)].number;
 assert(g==target && back==target && k==0);
 ++count;
 if(id==13&&lock&&shape==3)std::cout<<x<<" yK "<<k<<" deep "<<g<<" back "<<back<<"\n";
 go(edge,32767);int r=col(i+side*2);go(r,32767);assert(go(r,32767+side*28000)==(lock?0:-1));if(lock)assert(!go(edge,32767+side*28000));
}

std::cout<<"PASS "<<count<<" diagonal entries, reverse availability and lockout checks\n";
}
