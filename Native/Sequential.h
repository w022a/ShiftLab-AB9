// ShiftLab adaptation of Ken Monteith's BonusFFB SeqShifter.cpp (GPL-3.0-or-later).
// Reuse the existing three continuous gearbox springs. Positive Y means pull/upshift.
struct Sequential {
 bool armed=false;
 int stroke=0,blocked=0;
 static bool neutral(int y,const Options& o){return std::abs(y-32767)<=seqReset(o);}
 int tick(DeviceInfo& out,const Options& o,int x,int y,int limit){
    int distance=std::abs(y-32767),sign=y<32767?-1:1;
    int threshold=seqThreshold(o);
    if(neutral(y,o)){armed=true;stroke=0;blocked=limit;}
    else if(!limit)blocked=0;
    if(armed&&distance>=threshold){
       armed=false;
       if(blocked!=sign)stroke=sign;
    }
    if(stroke&&(stroke!=sign||distance<threshold))stroke=0;
    auto condition=[&](const char* name){
       auto& e=out.effects.at(name);e.dirty=true;
       return static_cast<DICONDITION*>(e.params->lpvTypeSpecificParams);
    };
    auto rail=condition("slotSpring");
    rail[0]={-joystickPositionToFFBOffset(x),10000,10000,10000,10000,0};
    int pos=joystickPositionToFFBOffset(y);
    int edge=sign*(blocked==sign?400:o.depth*100);
    rail[1]={};
    if(std::abs(pos)>=std::abs(edge)){
       int anchor=edge-int((pos-edge)*2.5);
       rail[1]={std::clamp(anchor,-10000,10000),10000,10000,10000,10000,0};
    }
    long center=-100*o.longitudinal;
    *condition("neutralSpring")={0,center,center,10000,10000,0};
    long k=stroke?-100*o.detent:(o.resistance?-10000:0);
    DWORD cap=stroke?10000:100*o.resistance;
    *condition("detentSpring")={stroke?sign*o.depth*100:-pos,k,k,cap,cap,0};
    return stroke;
 }
};
