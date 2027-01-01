#pragma once
// Wire layout mirrored in Plugin/Telemetry/Feed.cs. All values are integers.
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
 valid(o.grind,0,100)&&valid(o.rpm,0,100)&&valid(o.size,5,40)&&valid(o.bias,-15,15)&&valid(o.shape,0,3)&&valid(o.gateWidth,75,125)&&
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
 enum { Ready=0, Withdraw=1, Lateral=2, Settle=3, Wait=4 };
 static constexpr int centre=32767, capture=2000, envelope=2300, quietDelta=250;
 int resets=0,peakDelta=0;
 int phase=Ready,tx=0,ty=0,goal=32767,origin=0,best=65536,watchX=0,watchY=0;
 long long began=0,last=0,progress=0,watchUs=0,stable=-1;
 void begin(int x,int y,int target,long long now,long long positionUs=-1){
   *this=Startup{};
   phase=Withdraw;tx=origin=watchX=x;ty=watchY=y;goal=target;
   began=last=progress=now;watchUs=positionUs<0?now*1000:positionUs;
 }
 void prepare(int x,int y,int target,long long now){
   phase=Wait;goal=target;watchX=x;watchY=y;stable=now;
 }
 int displacement(int x,int y) const{return std::max(std::abs(x-watchX),std::abs(y-watchY));}
 bool rested(int x,int y,long long now,bool interrupted){
   int delta=displacement(x,y);
   peakDelta=std::max(peakDelta,delta);
   if(interrupted||delta>quietDelta){++resets;prepare(x,y,goal,now);}
   return now-stable>=250;
 }
 bool inside(int x,int y,int tolerance) const{
   return std::abs(x-goal)<=envelope && std::abs(y-centre)<=tolerance;
 }
 static int advance(int target,int actual,int end,int step){
   int delta=std::clamp(end-target,-step,step);
   return std::clamp(target+delta,actual-4000,actual+4000);
 }
 // Only retry after real travel towards home. Use the existing handover
 // envelope for eligibility, never for engaging a gear or increasing gain.
 bool nearStall(int x,int y,int tolerance) const{
   int dx=std::abs(x-goal);
   return phase==Lateral && tx==goal && dx>capture && inside(x,y,tolerance) && std::abs(origin-goal)>=dx+1000 &&
       dx<=best+250;
 }
 static constexpr int guidePercent=3, countsPerMs=20, phaseTimeoutMs=2600;
 static int gain(int master){return std::min(master,guidePercent);}
 static long long allowedTravel(long long us){return 900+55*us/1000;}
 int sample(int x,int y,long long now,int tolerance,long long positionUs=-1,bool supportReady=true){
   if(!phase)return 0;
   if(now-began>12000)return -1;
   if(now-last>100||now<last)return -2;
   const int step=int(std::min(25LL,now-last))*countsPerMs;
   last=now;
   // Compare against a short moving time window, not a single noisy frame.
   // Pure geometry replays supply only integer milliseconds.
   if(positionUs<0)positionUs=now*1000;
   const auto dtUs=positionUs-watchUs;
   if(dtUs<0)return -2;
   int movement=displacement(x,y);
   if(movement>allowedTravel(dtUs))return -3;
   if(dtUs>=50000){watchX=x;watchY=y;watchUs=positionUs;}
   const int dy=std::abs(y-centre),dx=std::abs(x-goal);
   const bool withdrawing=phase==Withdraw;
   if(withdrawing && std::abs(x-origin)>3800)return deviate("lateral drift during withdrawal");
   if(!withdrawing && dy>tolerance+700)return deviate("left neutral channel");
   if(std::abs(x-tx)>4800)return deviate("X target error");
   if(std::abs(y-ty)>4800)return deviate("Y target error");

   // Track drift in every phase. Movement cannot extend the settling deadline.
   int distance=withdrawing?dy:dx;
   if(distance>best+1800)return deviate("moving away from goal");
   if(distance+250<best){best=distance;if(phase!=Settle)progress=now;}
   if(now-progress>phaseTimeoutMs)return phase==Settle?-6:-5;

   // Only one axis may consume this tick's travel budget.
   if(withdrawing){
      ty=advance(ty,y,centre,step);
      if(ty!=centre || dy>tolerance)return phase;
      phase=Lateral;best=dx;progress=now;
   }else if(phase==Lateral)tx=advance(tx,x,goal,step);
   if(phase==Settle && dx>envelope)return deviate("lever left centre");
   if(tx!=goal || dx>capture || dy>tolerance){stable=-1;return phase;}
   if(phase!=Settle){phase=Settle;progress=now;}
   if(stable<0 || movement>quietDelta)stable=now;
   if(now-stable>=400 && supportReady)phase=Ready;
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
