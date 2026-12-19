// GPL-3.0. Sensitivity study, not a calibrated AB9 plant. Build with
// g++ -O2 -std=c++17 -I Native Tests/FastDownshift.cpp -o downshift
#define SIMULATE
#include "Core.h"
#include <cassert>
#include <iostream>
#include <cmath>
static double spring(const DICONDITION& d,double x){
    double delta=d.lOffset/10000.-x;
    return delta*(delta>0?d.lNegativeCoefficient:d.lPositiveCoefficient)/10000.;
}
int main(){
 std::cout<<"direction,shape,channel,throw_ms,omega,damping,drag,x_at_neutral_exit,first_gear,gear_after_80ms\n";
 for(int from:{2,5})for(int shape:{0,1,2,3})for(int channel:{33,38,45})
 for(int duration:{80,100,120,140,160,180,200,240,300})
 for(int omega:{40,55,70,85,100})for(double damping:{.45,.65,.85})for(double drag:{0.,.025}){
    Options o{2,100,100,100,50,45,20,75,39,100,6};
    o.layout=13;o.size=35;o.shape=shape;o.channel=channel;o.longitudinal=30;
    o.damper=25;o.friction=15;o.grindRpm=1500;o.retention=50;o.load=40;
    Core g(o);
    auto axis=[&](const char* name){return static_cast<DICONDITION*>(g.output.effects.at(name).params->lpvTypeSpecificParams)[0];};
    int start=from==2?0:43690;
    assert(!g.tick(start,32767,100,0,20000,0,1,0));
    assert(g.tick(start,from==2?65534:0,100,0,20000,0,1,5)==from);
    // X free from rest, no hand force on X. Smooth fast Y travel with clutch down.
    // 5 ms controller; integrate X at 1 ms. Unknown effective inertia, damping
    // and friction are swept, not inferred from the Windows driver settings.
    double x=from==2?-1.:1./3,v=0,edge=-1;
    int first=0,gear=0;
    DICONDITION rail{},centre{};
    for(int ms=0;ms<=duration+80;++ms){
        if(ms%5==0){
            double u=std::min(1.,double(ms)/duration);
            double y=2*u*u*(3-2*u)-1;
            int raw=int(std::lround(32767.5*(1+x)));
            if(edge<0&&y>channel*.01)edge=raw;
            gear=g.tick(raw,int(std::lround(32767*(1+(from==2?-y:y)))),100,0,20000,0,1,ms+10);
            if(y>0&&gear&&!first)first=gear;
            rail=axis("slotSpring");centre=axis("neutralSpring");
        }
        double drive=std::clamp(spring(rail,x)+spring(centre,x),-1.,1.);
        v+=.001*(omega*omega*drive-2*damping*omega*std::sqrt(.45)*v);
        v=std::copysign(std::max(0.,std::abs(v)-.001*omega*omega*drag),v);
        x=std::clamp(x+.001*v,-1.,1.);
    }
    std::cout<<from<<','<<shape<<','<<channel<<','<<duration<<','<<omega<<','<<damping<<','<<drag<<','<<int(edge)<<','<<first<<','<<gear<<'\n';
 }
}
