#define DIRECTINPUT_VERSION 0x0800
#include <windows.h>
#include <dinput.h>
#include <cstdio>
#include "policy.h"
struct Scan {
    unsigned count=0,total=0;
    GUID id{};
    bool ok=true;
    static BOOL CALLBACK add(const DIDEVICEINSTANCEW* item,void* p){
        Scan& s=*static_cast<Scan*>(p);
        ++s.total;
        bool candidate=item->guidProduct.Data1==policy::target ||
           !_wcsicmp(item->tszProductName,L"MOZA AB9 FFB Base");
        if(!candidate)return DIENUM_CONTINUE;
        if(_wcsicmp(item->tszProductName,L"MOZA AB9 FFB Base"))s.ok=false;
        ++s.count;s.id=item->guidInstance;
        return DIENUM_CONTINUE;
    }
};
int main(){
    IDirectInput8W* di=nullptr;
    HRESULT hr=DirectInput8Create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,(void**)&di,nullptr);
    printf("%u-bit DirectInput 0x%08lX\n",unsigned(sizeof(void*)*8),DWORD(hr));
    if(hr!=DI_OK||!di)return policy::unknown;
    Scan s[4];
    bool ok=true;
    const char* label[]={"ordinary","include hidden","FFB ordinary","FFB include hidden"};
    for(unsigned i=0;i<4;i++){
        hr=di->EnumDevices(DI8DEVCLASS_GAMECTRL,Scan::add,&s[i],DIEDFL_ATTACHEDONLY|
          ((i&1)?DIEDFL_INCLUDEHIDDEN:0)|((i&2)?DIEDFL_FORCEFEEDBACK:0));
        printf("  %-19s AB9=%u total=%u hr=%08lX\n",label[i],s[i].count,s[i].total,DWORD(hr));
        ok=ok && hr==DI_OK && s[i].ok;
    }
    for(auto& x:s)if(x.count && !IsEqualGUID(x.id,s[1].id))ok=false;
    IDirectInputDevice8W* dev=nullptr;
    DIDEVCAPS c{};c.dwSize=sizeof c;
    if(s[1].count!=1 || di->CreateDevice(s[1].id,&dev,nullptr)!=DI_OK || !dev)ok=false;
    if(dev){
        DIPROPDWORD prop{};prop.diph={sizeof prop,sizeof prop.diph,0,DIPH_DEVICE};
        hr=dev->GetProperty(DIPROP_VIDPID,&prop.diph);
        if(hr!=DI_OK || prop.dwData!=policy::target)ok=false;
        if(dev->GetCapabilities(&c)!=DI_OK || !(c.dwFlags&DIDC_FORCEFEEDBACK))ok=false;
        dev->Release();
    }
    di->Release();
    bool hidden=(c.dwFlags&DIDC_HIDDEN)!=0;
    printf("  Identity + FFB verified=%d hidden cap=%d\n",ok,hidden);
    return policy::classify(ok,s[0].count,s[1].count,s[2].count,s[3].count,hidden);
}
