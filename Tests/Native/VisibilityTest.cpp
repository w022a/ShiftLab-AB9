#include "VisibilityPolicy.h"
#include <cassert>
#include <initializer_list>
#include <cstdio>
using namespace policy;
int main(){
    for(unsigned i=0;i<324;++i){
        unsigned a=i%3,b=i/3%3,c=i/9%3,d=i/27%3;
        bool cap=i/81%2,id=i/162;
        auto s=classify(id,a,b,c,d,cap);
        assert((s==visible)==(id&&a==1&&b==1&&c==1&&d==1&&!cap));
        assert((s==hidden)==(id&&!a&&b==1&&!c&&d==1&&cap));
    }
    assert(flagsOK(1,1,0,0)&&flagsOK(0,0,hide,hide));
    assert(!flagsOK(1,0,0,0)&&!flagsOK(0,0,1,1)&&!flagsOK(0,0,0,hide)&&!flagsOK(~0u,~0u,0,0));
    for(unsigned x=0;x<16;x++){
        assert(keep(x&1,x&2,x&4?hidden:visible)==((x&7)==7));
    }
    assert(noDevice(true,0,0,0,0)&&!noDevice(false,0,0,0,0)&&!noDevice(true,0,1,0,0));
    for(State s:{unknown,absent,hidden,visible})for(int x=0;x<16;x++)for(unsigned f:{0u,hide,1u}){
        const auto a=recovery(s,x&1,x&2,x&4,x&8,f);
        if(a==Recovery::reset)assert((x&7)==7 && f==hide && (s==hidden||s==absent));
        if(a==Recovery::verify)assert((x&12)==12 && !f && (s==visible||s==absent));
        if(!f||!(x&1)||!(x&2))assert(a!=Recovery::reset);
    }
    assert(recovery(absent,true,true,true,false,hide)==Recovery::reset);
    assert(recovery(hidden,true,true,true,true,hide)==Recovery::reset);
    assert(recovery(absent,true,true,true,true,0)==Recovery::verify);
    assert(recovery(visible,false,false,true,true,0)==Recovery::verify);
    puts("Policy checks passed");
}
