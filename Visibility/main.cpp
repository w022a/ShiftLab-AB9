#define DIRECTINPUT_VERSION 0x0800
#define _UNICODE
#include <windows.h>
#include <dinput.h>
#include <dinputd.h>
#include <shlobj.h>
#include <cstdio>
#include <string>
#include <cstring>
#include "policy.h"
using namespace policy;
static_assert((JOYTYPE_GAMEHIDE|JOYTYPE_HIDEACTIVE)==hide);
const wchar_t typeId[]=L"VID_346E&PID_1000", model[]=L"MOZA AB9 FFB Base";
const wchar_t regPath[]=L"SYSTEM\\CurrentControlSet\\Control\\MediaProperties\\PrivateProperties\\Joystick\\OEM\\VID_346E&PID_1000";
std::wstring bin,backup,report,marker;
HWND win,box;
std::string logData;
void note(const char* fmt,...){
    char line[2048]{};
    va_list args;va_start(args,fmt);vsnprintf(line,sizeof line,fmt,args);va_end(args);
    logData+=line;logData+="\r\n";
    SetWindowTextA(box,logData.c_str());
    SendMessage(box,EM_SETSEL,-1,-1);SendMessage(box,EM_SCROLLCARET,0,0);
    UpdateWindow(box);
    FILE* f=_wfopen(report.c_str(),L"ab");
    if(f){fprintf(f,"%s\r\n",line);fclose(f);}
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
unsigned probe(const wchar_t* name){
    std::wstring exe=bin+name;
    SECURITY_ATTRIBUTES sa{sizeof sa,nullptr,TRUE};
    HANDLE rd,wr;
    if(!CreatePipe(&rd,&wr,&sa,4096))return unknown;
    SetHandleInformation(rd,HANDLE_FLAG_INHERIT,0);
    STARTUPINFOW si{};si.cb=sizeof si;si.dwFlags=STARTF_USESTDHANDLES;
    si.hStdOutput=si.hStdError=wr;
    si.hStdInput=CreateFileW(L"NUL",GENERIC_READ,FILE_SHARE_READ|FILE_SHARE_WRITE,&sa,OPEN_EXISTING,0,nullptr);
    PROCESS_INFORMATION pi{};
    BOOL started=CreateProcessW(exe.c_str(),nullptr,nullptr,nullptr,TRUE,CREATE_NO_WINDOW,nullptr,bin.c_str(),&si,&pi);
    if(si.hStdInput!=INVALID_HANDLE_VALUE)CloseHandle(si.hStdInput);
    CloseHandle(wr);
    DWORD result=unknown;
    if(started){
        if(WaitForSingleObject(pi.hProcess,10000)==WAIT_OBJECT_0){
            GetExitCodeProcess(pi.hProcess,&result);
            char data[1500]{};DWORD n=0;
            if(ReadFile(rd,data,sizeof(data)-1,&n,nullptr)&&n)note("%s",data);
            else result=unknown;
        }else{TerminateProcess(pi.hProcess,1);note("Read-only probe timeout.");}
        CloseHandle(pi.hThread);CloseHandle(pi.hProcess);
    }else note("Probe launch failed. Extract the complete ZIP.");
    CloseHandle(rd);return result;
}
State check(){
    auto a=probe(L"Probe32.exe"); auto b=probe(L"Probe64.exe");
    State s=agree(a,b);
    note("Both scans: %s",s==visible?"VISIBLE":s==hidden?"HIDDEN, discoverable with INCLUDEHIDDEN":"INCONCLUSIVE");
    return s;
}
DWORD readFlags(){Config c;c.open(false);return c.flags();}
void restore(){
    require(valid(),"Missing or invalid backup. No restoration attempted.");
    note("Checking restoration...");
    {
        Config c;c.open(true);
        require(baseline(false),"OEM identity changed. Restore blocked.");
        DWORD v=c.flags();
        if(v==hide || !baseline() || check()!=visible){
            note("Requesting original zero flags.");
            if(!c.set(0))note("Restore API did not confirm all steps. Checking actual state.");
        }
    }
    Sleep(500);
    auto state=check();
    bool exact=baseline();
    require(readFlags()==0 && state==visible,"RESTORE UNCONFIRMED. Reconnect the AB9 and retry Restore.");
    require(exact,"Visibility restored but OEM records differ. Keep backup and send report.");
    require(DeleteFileW(backup.c_str()),"Restored. Could not clear the backup marker.");
    note("RESTORED. Original OEM values, flags and normal visibility verified.");
}
bool attempted=false;
HANDLE permission=nullptr;
void allowed(){
    if(permission)require(WaitForSingleObject(permission,0)==WAIT_OBJECT_0,"ShiftLab cancelled the change.");
}
void hideDevice(){
    require(!pending(),"Backup already present. Restore first.");
    auto s=check();
    bool ok=false;
    {
        Config c;c.open(true);
        bool exact=baseline();
        require(allowHide(s,exact,pending(),c.flags()),"Preflight failed. No change requested.");
        allowed();
        save();
        attempted=true;
        ok=c.set(hide);
    }
    Sleep(500);
    State after=check();
    if(!keep(ok,readFlags()==hide,after))throw "Hide not verified on both architectures.";
    note("HIDDEN. Use Restore AB9 to make the device visible to other DirectInput applications.");
}
bool busy=false;
void run(int id){
    if(busy)return;
    busy=true;
    if(id!=1 && MessageBoxW(win,id==2?
        L"Stop forces and close SimHub, games and controller tools first.\n\nHide ALL MOZA AB9 units from normal DirectInput discovery? This setting can persist after exit or restart. Games and other tools may lose access. Use Restore AB9 to undo the change. Recovery is not guaranteed.":
        L"Close SimHub, games and controller tools. Restore the saved AB9 visibility configuration?",
        L"ShiftLab AB9 visibility",MB_YESNO|MB_DEFBUTTON2|MB_ICONWARNING)!=IDYES){busy=false;return;}
    for(int i=1;i<=3;i++)EnableWindow(GetDlgItem(win,i),FALSE);
    SYSTEMTIME t;GetLocalTime(&t);
    note("\r\n%04u-%02u-%02u %02u:%02u:%02u  %s  v1.5",t.wYear,t.wMonth,t.wDay,t.wHour,t.wMinute,t.wSecond,id==2?"HIDE":id==3?"RESTORE":"CHECK");
    try{
        if(id==2)hideDevice();
        if(id==3){
            HANDLE file=CreateFileW(marker.c_str(),GENERIC_WRITE,FILE_SHARE_READ,nullptr,OPEN_ALWAYS,FILE_ATTRIBUTE_NORMAL,nullptr);
            require(file!=INVALID_HANDLE_VALUE,"Cannot persist keep-visible preference.");
            CloseHandle(file);restore();
        }
        if(id==1){check();baseline();readFlags();}
    }catch(const char* e){
        note("%s",e);
        if(id==2 && attempted){
            note("Attempting automatic rollback.");
            try{restore();}catch(const char* err){note("%s",err);}
        }
    }
    attempted=false;
    if(pending())note("BACKUP PRESENT. Restore before resuming normal use.");
    for(int i=1;i<=3;i++)EnableWindow(GetDlgItem(win,i),TRUE);
    busy=false;
}
LRESULT CALLBACK wnd(HWND h,UINT msg,WPARAM w,LPARAM l){
    switch(msg){
        case WM_COMMAND:
            if(LOWORD(w)>=1&&LOWORD(w)<=3&&HIWORD(w)==BN_CLICKED)run(LOWORD(w));
            return 0;
        case WM_CLOSE:
            if(busy)return 0;
            if(pending()&&MessageBoxW(h,L"Backup present. Closing will NOT restore the AB9. Exit anyway?",L"Restore recommended",MB_YESNO|MB_DEFBUTTON2|MB_ICONWARNING)!=IDYES)return 0;
            DestroyWindow(h);return 0;
        case WM_DESTROY:PostQuitMessage(0);return 0;
    }
    return DefWindowProcW(h,msg,w,l);
}
// Exit 10/11 verified visible/hidden. 12 = refused, 13 = unverified recovery.
int automatic(std::wstring cmd){
    if(cmd==L"--check")return check();
    bool undo=cmd.find(L"--restore ")==0;
    if(!undo && cmd.find(L"--hide ")!=0)return 12;
    auto token=cmd.substr(undo?10:7);
    if(token.size()!=32 || token.find_first_not_of(L"0123456789abcdef")!=std::wstring::npos)return 12;
    permission=OpenEventW(SYNCHRONIZE,FALSE,(L"Local\\ShiftLabAB9"+token).c_str());
    if(!permission)return 12;
    try{
        note("ShiftLab AB9 %s",undo?"restore":"startup");
        State before=check();
        if(undo){
            allowed();
            if(!pending() && before==visible && baseline() && readFlags()==0)return visible;
            require(valid(),"Missing or invalid backup.");
            restore();return visible;
        }
        if(before==hidden)return hidden;
        if(before!=visible||pending())return 12;
        hideDevice();return hidden;
    }catch(const char* why){
        note("%s",why);
        if(attempted){
            try{restore();return 14;}catch(const char* problem){note("%s",problem);return 13;}
        }
        return undo?13:12;
    }
}
int WINAPI wWinMain(HINSTANCE inst,HINSTANCE,LPWSTR command,int){
    HANDLE mutex=CreateMutexW(nullptr,FALSE,L"Local\\ShiftLabAB9Visibility13");
    if(!mutex||GetLastError()==ERROR_ALREADY_EXISTS)return 1;
    wchar_t path[MAX_PATH]{};
    DWORD len=GetModuleFileNameW(nullptr,path,MAX_PATH);
    if(!len || len>=MAX_PATH)return 1;
    bin=path;bin.resize(bin.find_last_of(L'\\')+1);
    if(FAILED(SHGetFolderPathW(nullptr,CSIDL_LOCAL_APPDATA,nullptr,0,path)))return 1;
    std::wstring dir=std::wstring(path)+L"\\ShiftLab-AB9-Visibility";
    if(!CreateDirectoryW(dir.c_str(),nullptr)&&GetLastError()!=ERROR_ALREADY_EXISTS)return 1;
    marker=dir+L"\\keep-visible";
    backup=dir+L"\\baseline.txt";report=dir+L"\\AB9-report.txt";
    WNDCLASSW wc{};wc.lpfnWndProc=wnd;wc.hInstance=inst;wc.lpszClassName=L"AB9Visibility";
    wc.hCursor=LoadCursor(nullptr,IDC_ARROW);wc.hbrBackground=(HBRUSH)(COLOR_BTNFACE+1);
    RegisterClassW(&wc);
    win=CreateWindowW(wc.lpszClassName,L"ShiftLab AB9   /   DirectInput visibility 1.5",
        WS_OVERLAPPED|WS_CAPTION|WS_SYSMENU|WS_MINIMIZEBOX,CW_USEDEFAULT,CW_USEDEFAULT,710,570,nullptr,nullptr,inst,nullptr);
    if(!win)return 1;
    auto add=[&](LPCWSTR cls,LPCWSTR text,int x,int y,int width,int height,int id,DWORD style){
        HWND c=CreateWindowW(cls,text,WS_CHILD|WS_VISIBLE|style,x,y,width,height,win,(HMENU)(INT_PTR)id,inst,nullptr);
        SendMessageW(c,WM_SETFONT,(WPARAM)GetStockObject(id==4?ANSI_FIXED_FONT:DEFAULT_GUI_FONT),TRUE);
        return c;
    };
    add(L"STATIC",L"MOZA AB9 FFB Base    /    Flight mode    /    Close games and SimHub first. Hiding can persist after restart.",14,12,665,22,0,0);
    add(L"BUTTON",L"Check visibility",14,40,212,34,1,0);
    add(L"BUTTON",L"Hide AB9...",238,40,212,34,2,0);
    add(L"BUTTON",L"Restore AB9...",462,40,212,34,3,0);
    box=add(L"EDIT",L"",14,86,660,400,4,ES_MULTILINE|ES_READONLY|WS_VSCROLL|WS_BORDER);
    add(L"STATIC",L"Report: %LOCALAPPDATA%\\ShiftLab-AB9-Visibility\\AB9-report.txt",14,496,660,22,0,0);
    if(command && *command)return automatic(command);
    ShowWindow(win,SW_SHOW);UpdateWindow(win);
    run(1);
    MSG m{};while(GetMessage(&m,nullptr,0,0)>0){TranslateMessage(&m);DispatchMessage(&m);}
    CloseHandle(mutex);return 0;
}
