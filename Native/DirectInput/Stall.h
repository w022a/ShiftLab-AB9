// GPLv3. 0.15 recovery gate. All times are monotonic milliseconds.
#pragma once
struct StallGate {
 using Tick=unsigned long long;
 bool pending=false;
 Tick since=0;
 int x=0,y=0,gear=0,neutral=0;
 bool interval=false;
 static constexpr unsigned windowMs=500;
 static constexpr unsigned continuousUs=0xffffffffu; // DirectInput INFINITE
 static constexpr unsigned durationUs=2000000, transientUs=1000000;
 static bool alive(Tick now,Tick expires){return expires>now && expires-now>20;}
 bool eligible(Tick now,bool steady) const {
    return pending && steady && now>=since && now-since<1000;
 }
 bool unchanged(int a,int b,int g,int n,bool seated=false) const {
    return std::abs(a-x)<=1024 && std::abs(b-y)<=(seated&&gear!=0&&!neutral?3072:1024) && gear==g && neutral==n;
 }
 bool accept(Tick now,int a,int b,int g,int n,int playing,int total,bool seated=false) const {
    return eligible(now,total>=3 && playing==total) && unchanged(a,b,g,n,seated);
 }
};
