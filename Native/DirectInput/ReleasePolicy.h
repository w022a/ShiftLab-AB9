// No successful release without two separate driver confirmations.
#pragma once
inline int releaseResult(bool uncertain,bool hard,bool loss,bool primaryLost,bool guideAbort=false){
 return uncertain?(loss&&!hard?2:0):primaryLost?3:guideAbort&&!hard?4:1;
}
template<class StopAll,class ReadStopped>
bool verifyQuiet(bool sameDevice,StopAll stop,ReadStopped read){
 return sameDevice&&stop()&&read()&&read();
}
