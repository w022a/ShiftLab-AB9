#define SIMULATE
#include "Core.h"
#include <cassert>
#include <iostream>
int main(){
 int runs=0;
 for(int x:{0,21845,32767,62258,65535})for(int y:{0,29411,32767,65535})
 for(int home:{32767,21845,62258})for(int step:{1,4,5,10,16}) {
   Startup s; s.begin(x,y,home,0);int px=x,py=y;
   for(int t=step;t<=12000 && s.phase;t+=step){
      if(t%16<step){px=s.tx;py=s.ty;}
      int ox=s.tx,oy=s.ty;
      assert(s.sample(px,py,t,2600)>=0);
      assert(std::abs(s.tx-ox)+std::abs(s.ty-oy)<=20*step);
      if(s.tx!=ox)assert(std::abs(py-32767)<=2600);
   }
   assert(s.phase==0 && s.tx==home && s.ty==32767);runs++;
 }
 std::cout<<"PASS "<<runs<<" synthetic starts, 16 ms ideal tracking, bounded speed and neutral before lateral travel\n";
}
