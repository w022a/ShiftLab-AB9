// GPL-3.0-or-later. Soft travel limiter for the periodic X effect only.
#pragma once
#include <algorithm>
#include <cstdlib>
struct VibrationLimiter {
 using Time=unsigned long long;
 // Keep the last two completed strokes plus the current one.
 // Ignore small changes of direction below the displacement dead band.
 struct Stroke {int span=0; Time end=0;};
 Stroke older,recent;
 int origin=0,peak=0,direction=0,gear=0,percent=100;
 Time peakAt=0;
 Time recoverAt=0;
 // Peak-to-peak travel in raw counts (65535 full range). Quantise downward
 // in five-point steps to avoid parameter churn around a threshold.
 static int ceiling(int span){
   constexpr int x[]={328,492,655,983,1311};
   constexpr int y[]={100,85,60,25,0};
   if(span<=x[0])return 100;
   for(int i=1;i<5;i++)if(span<=x[i]){
     int drop=(span-x[i-1])*(y[i-1]-y[i])/(x[i]-x[i-1]);
     return (y[i-1]-drop)/5*5;
   }
   return 0;
 }
 int repeatingSpan(Time now,int x){
   if(now-peakAt>80){
     origin=peak=x;peakAt=now;direction=0;older=recent={};
   }
   if(!direction){
     if(std::abs(x-origin)<=328)return 0;
     direction=x>origin?1:-1;
     peak=x;peakAt=now;
   }else if(direction*(x-peak)>0){
     peak=x;peakAt=now;
   }else if(direction*(peak-x)>328){
     older=recent;recent={std::abs(peak-origin),peakAt};
     origin=peak;peak=x;peakAt=now;direction=-direction;
   }
   // A single slide or a slide plus one rebound is insufficient. The
   // weakest of three alternating strokes sets the cut, never the entry sweep.
   if(!older.span || now-older.end>80)return 0;
   return std::min({older.span,recent.span,std::abs(peak-origin)});
 }
 int update(Time now,int current,int x,int request){
   if(current!=gear || !current || !request){
     *this={};gear=request?current:0;origin=peak=x;peakAt=now;
     return request;
   }
   int cap=ceiling(repeatingSpan(now,x));
   if(cap<100){
     percent=std::min(percent,cap);
     recoverAt=now+300;
   }else if(percent<100 && now>=recoverAt){
     percent=std::min(100,percent+2);
     recoverAt=now+40;
   }
   return request*percent/100;
 }
};
