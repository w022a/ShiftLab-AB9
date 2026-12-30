#pragma once
// Wire layout mirrored in Plugin/Feed.cs. All values are integers.
constexpr int SeqLayout=16, ClassicFiveR=17;
struct Options {
 int mode,gain,width,depth,position,centre,resistance,detent,zone,grind,rpm;
 int size=25,bias=0,damper=0,inertia=0,friction=0,grindRpm=1800,assist=0;
 int longitudinal=20,channel=20,retention=0,load=40,layout=0,reset=50,shape=1,gateWidth=100,manualChannel=0;
};
inline bool valid(int n,int lo,int hi){return n>=lo&&n<=hi;}
inline bool acceptable(const Options& o){
 return (o.mode==0||o.mode==2)&&valid(o.reset,10,85)&&(valid(o.layout,0,3)||valid(o.layout,12,14)||o.layout==SeqLayout||o.layout==ClassicFiveR)&&valid(o.gain,0,100)&&(o.mode==0)==(o.gain==0)&&
 valid(o.width,60,100)&&valid(o.depth,o.layout==SeqLayout?20:65,100)&&valid(o.position,0,100)&&
 valid(o.centre,0,100)&&valid(o.resistance,0,100)&&valid(o.detent,0,100)&&valid(o.zone,10,45)&&
 valid(o.grind,0,100)&&valid(o.rpm,0,100)&&valid(o.size,5,40)&&valid(o.bias,-15,15)&&valid(o.shape,0,3)&&valid(o.gateWidth,80,120)&&
 valid(o.damper,0,100)&&valid(o.inertia,0,100)&&valid(o.friction,0,100)&&valid(o.grindRpm,600,12000)&&valid(o.assist,0,1)&&valid(o.longitudinal,0,100)&&valid(o.retention,0,100)&&valid(o.load,0,100)&&valid(o.manualChannel,0,1)&&valid(o.channel,5,45)&&
 (o.layout==SeqLayout||o.channel+5<=o.depth*(100-o.size)/100);
}
inline int seqThreshold(const Options& o){return 32767*o.depth*(100-o.size)/10000;}
inline int seqReset(const Options& o){return seqThreshold(o)*o.reset/100;}
// A new threshold must never cross the lever during a sequential stroke.
// Use this poll, not a delayed UI sample, and require both reset zones.
inline bool deferStroke(Options& next,const Options& current,int y){
 if(current.mode!=2||current.layout!=SeqLayout||next.layout!=SeqLayout||
    (next.depth==current.depth&&next.size==current.size&&next.reset==current.reset))return false;
 if(std::abs(y-32767)<=std::min(seqReset(current),seqReset(next)))return false;
 next.depth=current.depth;next.size=current.size;next.reset=current.reset;return true;
}
inline int windowY(const Options& o){return o.layout==SeqLayout?std::min(4000,seqThreshold(o)-250):std::min(4000,32767*o.channel/100-200);}
// Only the optional guide uses this path. Target motion is limited by
// elapsed time AND measured progress. Never advance against a stalled lever.
struct Startup {
 const char* deviation="";
 int deviate(const char* why){deviation=why;return -4;}
 int phase=1,tx=0,ty=0,goal=32767,origin=0,best=65536,watchX=0,watchY=0;
 long long began=0,last=0,progress=0,watchUs=0,stable=-1;
 void begin(int x,int y,int target,long long now,long long positionUs=-1){
   *this=Startup{};
   tx=origin=watchX=x;ty=watchY=y;goal=target;
   began=last=progress=now;watchUs=positionUs<0?now*1000:positionUs;
 }
 static int advance(int target,int actual,int end,int step){
   int delta=std::clamp(end-target,-step,step);
   return std::clamp(target+delta,actual-4000,actual+4000);
 }
 // Only retry after real travel towards home. Use the existing handover
 // envelope for eligibility, never for engaging a gear or increasing gain.
 bool nearStall(int x,int y,int tolerance) const{
   int dx=std::abs(x-goal);
   return phase==2 && tx==goal && ty==32767 && dx>2000 && dx<=2300 &&
       std::abs(y-32767)<=tolerance && std::abs(origin-goal)>=dx+1000 &&
       dx<=best+250;
 }
 int gain(long long now,int master) const{
   return std::min(master,phase&&now-progress>650?3:2);
 }
 static long long allowedTravel(long long us){return 900+55*us/1000;}
 int sample(int x,int y,long long now,int tolerance,long long positionUs=-1,bool supportReady=true){
   if(!phase)return 0;
   if(now-began>12000)return -1;
   if(now-last>100||now<last)return -2;
   const int step=int(std::min(25LL,now-last))*12;
   last=now;
   // Compare against a short moving time window, not a single noisy frame.
   // Pure geometry replays supply only integer milliseconds.
   if(positionUs<0)positionUs=now*1000;
   const auto dtUs=positionUs-watchUs;
   if(dtUs<0)return -2;
   int movement=std::max(std::abs(x-watchX),std::abs(y-watchY));
   if(movement>allowedTravel(dtUs))return -3;
   if(dtUs>=50000){watchX=x;watchY=y;watchUs=positionUs;}
   int dy=std::abs(y-32767),dx=std::abs(x-goal);
   if(phase==1 && std::abs(x-origin)>3800)return deviate("lateral drift during withdrawal");
   if(phase!=1 && dy>tolerance+700)return deviate("left neutral channel");
   if(std::abs(x-tx)>4800)return deviate("X target error");
   if(std::abs(y-ty)>4800)return deviate("Y target error");
   int distance=phase==1?dy:dx;
   if(distance>best+1800)return deviate("moving away from goal");
   if(distance+250<best){best=distance;progress=now;}
   if(now-progress>2600)return -5;
   if(phase==1){
      ty=advance(ty,y,32767,step);
      if(ty==32767 && dy<=tolerance){
         if(stable<0)stable=now;
         if(now-stable>=160){phase=2;stable=-1;best=65536;progress=now;}
      }else stable=-1;
   }else{
      tx=advance(tx,x,goal,step);
      if(tx==goal&&dx<=2000&&dy<=tolerance){
         phase=3;
         // Settle under the guide while the normal springs build.
         if(stable<0||movement>250)stable=now;
         if(now-stable>=400 && supportReady)phase=0;
      }else{
         // Once the springs are supporting the lever, tolerate small excursions
         // within the existing arming X and guide Y limits. Never count that
         // time towards the 400 ms dwell or restart the progress watchdog.
         stable=-1;
         if(phase!=3||dx>2300)phase=2;
      }
   }
   return phase;
 }
};
struct GainRamp {
 int value=0;long long last=0;
 int handoverTarget=0;
 int next(int target,long long now){
   if(!value){value=std::min(3,target);last=now;}
   // Only the initial target after a completed guide gets the faster ramp.
   if(target!=handoverTarget)handoverTarget=0;
   if(target<=value){value=target;last=now;handoverTarget=0;}
   else if(handoverTarget){
      // Retain fractional ticks, discard any backlog after a delayed frame.
      auto elapsed=now-last;
      if(elapsed>=5){
         value=std::min(target,value+int(std::min(2LL,elapsed/5)));
         last=now-elapsed%5;
         if(value==target)handoverTarget=0;
      }
   }
   else if(now-last>=50){++value;last=now;}
   return value;
 }
};
