#pragma once
namespace policy {
constexpr unsigned target=0x1000346e, hide=0x00180000;
enum State { unknown=0, visible=10, hidden=11, absent=15 };
inline State classify(bool identity, unsigned ordinary,unsigned inclusive,unsigned ffb,unsigned full,bool cap){
    if(!identity || inclusive!=1 || full!=1)return unknown;
    if(!ordinary && !ffb && cap)return hidden;
    if(ordinary==1 && ffb==1 && !cap)return visible;
    return unknown;
}
inline bool noDevice(bool scanned,unsigned a,unsigned b,unsigned c,unsigned d){
    return scanned && !(a||b||c||d);
}
enum class Recovery { stop, verify, reset };
inline Recovery recovery(State s,bool hasBackup,bool verifiedBackup,bool identity,bool exact,unsigned flags){
    if(!identity||s==unknown||(hasBackup&&!verifiedBackup))return Recovery::stop;
    if(flags==0 && exact && (s==visible||s==absent))return Recovery::verify;
    if(flags==hide && hasBackup && verifiedBackup && (s==hidden||s==absent))return Recovery::reset;
    return Recovery::stop;
}
inline bool flagsOK(unsigned a,unsigned b,unsigned v,unsigned w){
    return a==b && (a==0 || a==1) && v==w && (v==0 || v==hide);
}
inline bool keep(bool setOK,bool readOK,State state){
    return setOK && readOK && state==hidden;
}
}
