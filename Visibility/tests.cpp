#include "policy.h"
#include <cassert>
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
    assert(agree(10,11)==unknown && agree(0,0)==unknown && agree(11,11)==hidden);
    assert(flagsOK(1,1,0,0)&&flagsOK(0,0,hide,hide));
    assert(!flagsOK(1,0,0,0)&&!flagsOK(0,0,1,1)&&!flagsOK(0,0,0,hide)&&!flagsOK(~0u,~0u,0,0));
    for(unsigned x=0;x<16;x++){
        assert(allowHide(x&1?visible:hidden,x&2,x&4,x&8)==(x==3));
        assert(keep(x&1,x&2,x&4?hidden:visible)==((x&7)==7));
    }
    puts("Policy checks passed");
}
