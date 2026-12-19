#pragma once
namespace policy {
constexpr unsigned target=0x1000346e, hide=0x00180000;
enum State { unknown=0, visible=10, hidden=11 };
inline State classify(bool identity, unsigned ordinary,unsigned inclusive,unsigned ffb,unsigned full,bool cap){
    if(!identity || inclusive!=1 || full!=1)return unknown;
    if(!ordinary && !ffb && cap)return hidden;
    if(ordinary==1 && ffb==1 && !cap)return visible;
    return unknown;
}
inline State agree(unsigned x,unsigned y){
    return x==y && (x==visible || x==hidden)?State(x):unknown;
}
inline bool flagsOK(unsigned a,unsigned b,unsigned v,unsigned w){
    return a==b && (a==0 || a==1) && v==w && (v==0 || v==hide);
}
inline bool allowHide(State state,bool baseline,bool pending,unsigned flags){
    return state==visible && baseline && !pending && flags==0;
}
inline bool keep(bool setOK,bool readOK,State state){
    return setOK && readOK && state==hidden;
}
}
