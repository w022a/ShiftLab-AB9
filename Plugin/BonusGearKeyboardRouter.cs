// Experimental output-only adapter. Does not energize the AB9.
// Foreground game output uses the dedicated virtual-key path only.
using System;
using ShiftLab;
using MozaPlugin.Devices.StalksTruckSim;

namespace MozaPlugin.Devices.Ab9Flight
{
    internal interface IBonusGearKeySink
    {
        void Tap(string key);
        void Flush();

    }

    internal sealed class BonusAzomKeySink : IBonusGearKeySink
    {
        private readonly KeyboardSender _sender;
        internal bool Hold { get; }
        internal string Held => _held;
        private string _held = "";
        private readonly System.Diagnostics.Stopwatch _tap = new System.Diagnostics.Stopwatch();
        internal BonusAzomKeySink(KeyboardSender sender, int layout)
        {
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));
            Hold = layout != ShiftLab.Layout.Seq;
        }
        public void Tap(string key)
        {
            ReleaseHold();
            _sender.GearKey(key, true);
            _held = key;
            _tap.Restart();
        }
        public void Flush()
        {
            _sender.Flush();
            ReleaseHold();
        }
        internal void ReleaseHold()
        {
            if (_held.Length == 0) return;
            _sender.GearKey(_held, false);
            _held = "";
        }
        internal void Tick()
        {
            if (!Hold && _held.Length != 0 && _tap.ElapsedMilliseconds >= 30) ReleaseHold();
        }

    }

    // Logical gear is deliberately independent of the physical slot. In 5+R/6,
    // the physical reverse position can map to sixth or reverse based on speed.
    // Only the active force session can enable output.
    internal sealed class BonusGearKeyboardRouter
    {
        internal KeyMap Map=new KeyMap();
        internal int HeldLogical=>_keys is BonusAzomKeySink sink&&sink.Held.Length>0?_lastLogicalGear:0;
        internal int Physical=>_lastPhysicalGear;
        internal void Restore(int physical,int logical){
            if(!_enabled||physical==0||logical==0)return;
            _neutralObserved=true;
            _lastPhysicalGear=physical;_lastLogicalGear=logical;
            neutralArmed=Send(Map[logical==-1?0:logical]);
        }
        private readonly IBonusGearKeySink _keys;
        private bool neutralArmed;
        private long neutralSince=-1,releaseAt=-1;
        private bool Send(string key){
            if(string.IsNullOrEmpty(key)){
                (_keys as BonusAzomKeySink)?.ReleaseHold();
                return false;
            }
            _keys.Tap(key);
            Presses++;
            return true;
        }
        private void ResetNeutral(){
            neutralArmed=false;
            neutralSince=releaseAt=-1;
        }
        // Worker clock only. No timer callback can outlive the foreground session.
        private void UpdateNeutral(bool inChannel,long now){
            if(releaseAt>=0&&(!inChannel||now<0||now>=releaseAt)){
                (_keys as BonusAzomKeySink)?.ReleaseHold();
                releaseAt=-1;
            }
            if(now<0){ResetNeutral();return;}
            if(!inChannel){neutralSince=-1;return;}
            if(!neutralArmed)return;
            if(neutralSince<0)neutralSince=now;
            if(now-neutralSince<50)return;
            neutralArmed=false;
            if(Send(Map[KeyMap.Neutral]))releaseAt=now+70;
        }
        private int _lastLogicalGear;
        private int _lastPhysicalGear;
        private bool _enabled;
        // A new key can only be sent after observing neutral.
        // Enabling while the lever is already in gear must not type into a game.
        private bool _neutralObserved;
        internal void Tick() => (_keys as BonusAzomKeySink)?.Tick();
        internal int Presses { get; private set; }
        internal string OutputState => !_neutralObserved ? "waiting for neutral" :
            _keys is BonusAzomKeySink sink && sink.Held.Length > 0 ? $"key {sink.Held} down" :
            _lastPhysicalGear != 0 ? "return to neutral" : "ready";
        internal double ReverseSpeedThresholdKph { get; set; } = 16.1;
        internal bool SharedSixthReverse { get; set; } = true;
        internal BonusGearKeyboardRouter(IBonusGearKeySink keys) => _keys = keys ?? throw new ArgumentNullException(nameof(keys));

        internal void Enable()
        {
            ResetNeutral();
            _keys.Flush();
            _lastLogicalGear = 0;
            _lastPhysicalGear = 0;
            _neutralObserved = false;
            _enabled = true;
        }

        internal void Disable()
        {
            ResetNeutral();
            _enabled = false;
            _neutralObserved = false;
            _lastLogicalGear = 0;
            _lastPhysicalGear = 0;
            _keys.Flush();
        }

        // A delay never creates a new shift. Restore a previously held H key
        // only for the same foreground window, physical gear and logical mapping.
        internal void AfterDelay(bool sequential,int physical,bool flushed,bool sameWindow,double speed,bool validSpeed){
            if(!_enabled)return;
            if(sequential){Enable();return;}
            if(!flushed)return;
            bool shared=SharedSixthReverse&&physical==-1;
            int logical=shared&&Math.Abs(speed)>=Math.Max(0,ReverseSpeedThresholdKph)?6:physical;
            bool restore=sameWindow&&_neutralObserved&&physical!=0&&physical==_lastPhysicalGear&&
                logical==_lastLogicalGear&&(!shared||(validSpeed&&!double.IsNaN(speed)&&!double.IsInfinity(speed)));
            Enable();
            _neutralObserved=restore;
        }
        internal void Stroke(int direction,bool neutral,string down,string up){
            if(!_enabled)return;
            if(neutral){_neutralObserved=true;return;}
            if(!_neutralObserved||direction==0)return;
            _neutralObserved=false;
            Send(direction>0?up:down);
        }
        // physicalGear: 0=neutral, -1=reverse, 1..8 forward.
        // telemetryValid must be true to use speed-dependent reverse remapping.
        // Fail closed: when speed telemetry is missing, do not emit a
        // shared-gate selection. Require a return to neutral and fresh speed.
        internal int OnGear(int physicalGear, double speedKph, bool telemetryValid, bool inNeutral=true,long driveMs=-1)
        {
            if (!_enabled) return 0;
            if (physicalGear < -1 || physicalGear > 8) { Disable(); return 0; }
            bool freshSpeed = telemetryValid &&
                !double.IsNaN(speedKph) && !double.IsInfinity(speedKph);
            int logicalGear = physicalGear;
            if (SharedSixthReverse && physicalGear == -1 && freshSpeed &&
                Math.Abs(speedKph) >= Math.Max(0, ReverseSpeedThresholdKph))
                logicalGear = 6;
            // Only a fresh physical neutral -> engaged transition may produce a key.
            // The logical mapping is latched until the lever returns to neutral.
            UpdateNeutral(physicalGear==0&&inNeutral,driveMs);
            if (physicalGear == 0)
            {
                if(releaseAt<0)(_keys as BonusAzomKeySink)?.ReleaseHold();
                if(inNeutral)_neutralObserved=true;
                else if(_lastPhysicalGear!=0)_neutralObserved=false;
                _lastPhysicalGear = 0;
                _lastLogicalGear = 0;
                return 0;
            }
            if (!_neutralObserved) return 0;
            if (_lastPhysicalGear != 0)
                return _lastLogicalGear;
            // Do not guess reverse if the shared gate is selected without
            // reliable speed telemetry. Keep it suppressed until neutral.
            if (SharedSixthReverse && physicalGear == -1 && !freshSpeed)
            {
                _lastPhysicalGear = physicalGear;
                _lastLogicalGear = 0;
                return 0;
            }
            _lastPhysicalGear = physicalGear;
            _lastLogicalGear = logicalGear;
            try
            {
                neutralArmed=Send(Map[logicalGear==-1?0:logicalGear])&&driveMs>=0;
            }
            catch
            {
                // Do not continue routing after a failed output operation.
                _enabled = false;
                _neutralObserved = false;
                try { _keys.Flush(); } catch { /* preserve original failure */ }
                throw;
            }
            return logicalGear;
        }
    }
}
