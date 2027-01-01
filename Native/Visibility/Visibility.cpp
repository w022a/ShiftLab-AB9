#define DIRECTINPUT_VERSION 0x0800
#define _UNICODE
#include <windows.h>

#include <dinput.h>
#include <dinputd.h>
#include <shlobj.h>
#include <cstdio>
#include <string>
#include <cstring>
#include "VisibilityPolicy.h"
namespace {
using namespace policy;
static_assert((JOYTYPE_GAMEHIDE|JOYTYPE_HIDEACTIVE)==hide);
const wchar_t typeId[]=L"VID_346E&PID_1000", model[]=L"MOZA AB9 FFB Base";
const wchar_t regPath[]=L"SYSTEM\\CurrentControlSet\\Control\\MediaProperties\\PrivateProperties\\Joystick\\OEM\\VID_346E&PID_1000";
static std::wstring backup,report;
static HWND win;
// The visibility mutex serialises attempts. Keep details in memory until the outcome is known.
char details[4096];
size_t used;
void note(const char* fmt,...){
    if(used+3>=sizeof details)return;
    va_list args;va_start(args,fmt);
    int n=vsnprintf(details+used,sizeof details-used,fmt,args);
    va_end(args);
    if(n<0 || size_t(n)+used+3>sizeof details){details[used]=0;return;}
    used+=n;
    details[used++]='\r';details[used++]='\n';details[used]=0;
}
void require(bool ok,const char* reason){if(!ok)throw reason;}
bool hrOK(const char* fn,HRESULT hr){
    note("%s = 0x%08lX",fn,DWORD(hr));return hr==DI_OK;
}
const char original[]="AB9 Visibility 1.3\r\nVID_346E&PID_1000\r\nHKCU and HKLM each contain only:\r\nOEMName REG_SZ MOZA AB9 FFB Base\r\nOEMData REG_BINARY 0300881180000000\r\nFlags2 effective 00000000\r\n";
bool pending(){
    if(GetFileAttributesW(backup.c_str())!=INVALID_FILE_ATTRIBUTES)return true;
    return GetLastError()!=ERROR_FILE_NOT_FOUND;
}
bool valid(){
    HANDLE f=CreateFileW(backup.c_str(),GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,0,nullptr);
    if(f==INVALID_HANDLE_VALUE)return false;
    char data[sizeof original]{};DWORD n=0;
    bool ok=ReadFile(f,data,sizeof data,&n,nullptr)&&n==sizeof original-1&&!memcmp(original,data,n);
    CloseHandle(f);return ok;
}
void save(){
    HANDLE f=CreateFileW(backup.c_str(),GENERIC_WRITE,0,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr);
    require(f!=INVALID_HANDLE_VALUE,"Cannot create backup. No change requested.");
    DWORD n=0;
    bool ok=WriteFile(f,original,sizeof original-1,&n,nullptr)&&n==sizeof original-1&&FlushFileBuffers(f);
    CloseHandle(f);
    require(ok&&valid(),"Backup failed verification. No change requested.");
    note("Both original OEM records and zero flag baseline saved and verified.");
}
// Accept only the specific two-value records from the 1.2 report.
bool record(HKEY root,bool strict){
    HKEY k=nullptr;
    LONG r=RegOpenKeyExW(root,regPath,0,KEY_QUERY_VALUE,&k);
    if(r){note("OEM read error %ld",r);return false;}
    DWORD values=0,kind=0,n=sizeof model;
    wchar_t name[sizeof model/sizeof(wchar_t)]{};
    bool identity=RegQueryValueExW(k,L"OEMName",nullptr,&kind,(BYTE*)name,&n)==ERROR_SUCCESS &&
        kind==REG_SZ && n==sizeof model && !memcmp(name,model,n);
    BYTE data[64]{},expected[]={3,0,0x88,0x11,0x80,0,0,0};
    n=sizeof data;
    bool loaded=RegQueryValueExW(k,L"OEMData",nullptr,&kind,data,&n)==ERROR_SUCCESS && kind==REG_BINARY;
    bool exact=loaded && n==sizeof expected && !memcmp(data,expected,n) &&
       RegQueryInfoKeyW(k,nullptr,nullptr,nullptr,nullptr,nullptr,nullptr,&values,nullptr,nullptr,nullptr,nullptr)==ERROR_SUCCESS && values==2;
    RegCloseKey(k);
    note("%s OEM name match=%d original record=%d data size=%lu",root==HKEY_CURRENT_USER?"HKCU":"HKLM",identity,exact,n);
    return identity && (strict?exact:loaded);
}
bool baseline(bool strict=true){
    bool a=record(HKEY_CURRENT_USER,strict),b=record(HKEY_LOCAL_MACHINE,strict);
    return a&&b;
}
struct Config{
    IDirectInput8W* di=nullptr;
    IDirectInputJoyConfig8* cfg=nullptr;
    bool acquired=false;
    ~Config(){
        if(acquired)cfg->Unacquire();
        if(cfg)cfg->Release();
        if(di)di->Release();
    }
    void open(bool lock){
        require(hrOK("DirectInput",DirectInput8Create(GetModuleHandle(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,(void**)&di,nullptr))&&di,"DirectInput unavailable.");
        require(hrOK("JoyConfig",di->QueryInterface(IID_IDirectInputJoyConfig8,(void**)&cfg))&&cfg,"Configuration unavailable.");
        if(lock){
            require(hrOK("Cooperation",cfg->SetCooperativeLevel(win,DISCL_BACKGROUND|DISCL_EXCLUSIVE)),"Cannot set configuration cooperation.");
            acquired=hrOK("Configuration acquire",cfg->Acquire());
            require(acquired,"Configuration lock unavailable. Close controller applications.");
        }
        DIJOYTYPEINFO t{};t.dwSize=sizeof t;
        require(cfg->GetTypeInfo(typeId,&t,DITC_DISPLAYNAME)==DI_OK &&
            !wcsncmp(t.wszDisplayName,model,256),"Registered AB9 type missing or renamed.");
    }
    DWORD flags(){
        DWORD v[2],rc[2];
        for(int i=0;i<2;i++){
            DIJOYTYPEINFO t{};t.dwSize=sizeof t;t.dwFlags2=i?0x55555555:0xaaaaaaaa;
            rc[i]=DWORD(cfg->GetTypeInfo(typeId,&t,DITC_FLAGS2));v[i]=t.dwFlags2;
        }
        note("Flags2 %08lX/%08lX hr %08lX/%08lX",v[0],v[1],rc[0],rc[1]);
        require(flagsOK(rc[0],rc[1],v[0],v[1]),"Unexpected flags. Refusing to overwrite.");
        return v[0];
    }
    bool set(DWORD value){
        DIJOYTYPEINFO t{};t.dwSize=sizeof t;t.dwFlags2=value;
        wchar_t assigned[512]{};
        bool ok=hrOK("SetTypeInfo FLAGS2",cfg->SetTypeInfo(typeId,&t,DITC_FLAGS2,assigned));
        bool sent=hrOK("SendNotify",cfg->SendNotify());
        bool released=hrOK("Unacquire",cfg->Unacquire());
        acquired=!released;
        return ok&&sent&&released;
    }
};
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
State check(){
    IDirectInput8W* di=nullptr;
    HRESULT hr=DirectInput8Create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,(void**)&di,nullptr);
    note("%u-bit DirectInput 0x%08lX",unsigned(sizeof(void*)*8),DWORD(hr));
    if(hr!=DI_OK||!di)return policy::unknown;
    Scan s[4];
    bool ok=true;
    const char* label[]={"ordinary","include hidden","FFB ordinary","FFB include hidden"};
    for(unsigned i=0;i<4;i++){
        hr=di->EnumDevices(DI8DEVCLASS_GAMECTRL,Scan::add,&s[i],DIEDFL_ATTACHEDONLY|
          ((i&1)?DIEDFL_INCLUDEHIDDEN:0)|((i&2)?DIEDFL_FORCEFEEDBACK:0));
        note("  %-19s AB9=%u total=%u hr=%08lX",label[i],s[i].count,s[i].total,DWORD(hr));
        ok=ok && hr==DI_OK && s[i].ok;
    }
    if(policy::noDevice(ok,s[0].count,s[1].count,s[2].count,s[3].count)){
        di->Release();return policy::absent;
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
    note("  Identity + FFB verified=%d hidden cap=%d",ok,hidden);
    return policy::classify(ok,s[0].count,s[1].count,s[2].count,s[3].count,hidden);
}

DWORD readFlags(){Config c;c.open(false);return c.flags();}

int restore(){
    bool saved=pending();
    if(saved&&!valid())return 17;
    const auto before=check();
    if(!saved)return before==visible?10:before==hidden?17:12;
    bool notified=true;
    {
        Config c;c.open(true);
        auto action=recovery(before,true,true,baseline(false),baseline(),c.flags());
        require(action!=Recovery::stop,"Unrecognised AB9 settings. Backup retained.");
        if(action==Recovery::reset)notified=c.set(0);
    }
    Sleep(500);
    require(readFlags()==0&&baseline(),"Original settings unconfirmed.");
    State after=check();
    if(after==absent&&notified)return 15; // Keep backup for physical verification.
    require(after==visible,"AB9 visibility unconfirmed.");
    require(DeleteFileW(backup.c_str()),"Could not clear verified backup.");
    return 10;
}
int acquire(){
    const auto before=check();
    if(before==absent)return 15;
    if(before==hidden){
        if(!pending())return 11; // Pre-existing hide belongs to someone else.
        return valid()&&baseline(false)&&readFlags()==hide?11:13;
    }
    if(before!=visible)return 12;
    bool sent=false;
    {
        Config c;c.open(true);
        require(baseline()&&c.flags()==0,"AB9 preflight failed.");
        if(pending())require(valid(),"Invalid backup.");
        else save();
        sent=c.set(hide);
    }
    Sleep(500);
    try{
        if(keep(sent,readFlags()==hide,check()))return 11;
    }catch(const char* e){note("%s",e);}
    note("Hide not confirmed. Attempting rollback.");
    return restore()==10?14:13;
}
struct Window {
    Window(){win=CreateWindowExW(0,L"STATIC",L"",WS_POPUP,0,0,1,1,nullptr,nullptr,GetModuleHandleW(nullptr),nullptr);}
    ~Window(){if(win)DestroyWindow(win);win=nullptr;}
};
int change(bool hiding){
    wchar_t path[MAX_PATH]{};
    if(FAILED(SHGetFolderPathW(nullptr,CSIDL_LOCAL_APPDATA,nullptr,0,path)))return 12;
    const auto dir=std::wstring(path)+L"\\ShiftLab-AB9-Visibility";
    if(!CreateDirectoryW(dir.c_str(),nullptr)&&GetLastError()!=ERROR_ALREADY_EXISTS)return 12;
    backup=dir+L"\\baseline.txt";report=dir+L"\\AB9-report.txt";
    Window window;
    if(!win)return 12;
    try{return hiding?acquire():restore();}
    catch(const char* e){note("%s",e);return 13;}
}
void writeReport(bool hiding,int result){
    // Waiting for a disconnected base is recorded once by the session.
    if(report.empty() || (hiding && result==15))return;
    WIN32_FILE_ATTRIBUTE_DATA log{};
    if(GetFileAttributesExW(report.c_str(),GetFileExInfoStandard,&log)&&
       (log.nFileSizeHigh||log.nFileSizeLow>262144)){
        MoveFileExW(report.c_str(),(report+L".old").c_str(),MOVEFILE_REPLACE_EXISTING);
    }
    SYSTEMTIME t{};GetLocalTime(&t);
    FILE* f=_wfopen(report.c_str(),L"ab");
    if(!f)return;
    fprintf(f,"%04d-%02d-%02d %02d:%02d:%02d AB9 %s result %d\r\n%s",
        t.wYear,t.wMonth,t.wDay,t.wHour,t.wMinute,t.wSecond,hiding?"hide":"restore",result,
        result==(hiding?11:10)?"":details);
    fclose(f);
}
int guarded(bool hiding) noexcept {
    HANDLE mutex=CreateMutexW(nullptr,FALSE,L"Local\\ShiftLabAB9Visibility13");
    if(!mutex)return 12;
    if(GetLastError()==ERROR_ALREADY_EXISTS){CloseHandle(mutex);return 12;}
    int result=13;
    report.clear();used=0;details[0]=0;
    try{result=change(hiding);}catch(...){}
    try{writeReport(hiding,result);}catch(...){}
    CloseHandle(mutex);
    return result;
}
}
extern "C" __declspec(dllexport) int __cdecl SlHideAB9(){return guarded(true);}
extern "C" __declspec(dllexport) int __cdecl SlRestoreAB9(){return guarded(false);}
