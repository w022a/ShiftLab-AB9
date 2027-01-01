// Offline test types only. No hardware or OS bindings.
using GUID=int;using LONG=long;using DWORD=unsigned long;using HRESULT=int;
constexpr int DIJOFS_X=0,DIJOFS_Y=4,DI_OK=0,DIEP_TYPESPECIFICPARAMS=1,DIEP_NORESTART=2,
DIEFF_CARTESIAN=1,DIEFF_OBJECTOFFSETS=2,DI_FFNOMINALMAX=10000,DIEB_NOTRIGGER=-1,
GUID_Triangle=1,GUID_ConstantForce=2,GUID_Spring=3;
struct DICONDITION {long lOffset,lPositiveCoefficient,lNegativeCoefficient;DWORD dwPositiveSaturation,dwNegativeSaturation;long lDeadBand;};
struct DIPERIODIC {DWORD dwMagnitude;long lOffset;DWORD dwPhase,dwPeriod;};
struct DICONSTANTFORCE {long lMagnitude;};
struct DIEFFECT {DWORD dwSize,dwFlags,dwDuration,dwSamplePeriod,dwGain,dwTriggerButton,dwTriggerRepeatInterval,cAxes;DWORD* rgdwAxes;long* rglDirection;void* lpEnvelope;DWORD cbTypeSpecificParams;void* lpvTypeSpecificParams;DWORD dwStartDelay;};
