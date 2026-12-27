using System;
using MozaPlugin.Devices.Ab9Flight;
namespace ShiftLab {
 internal sealed class KeySession {
    internal enum State { Away, Paused, Menu, Drive }
    readonly BonusGearKeyboardRouter router;
    State state=State.Away;
    uint lastGame;
    int savedPhysical,savedLogical;
    long resumeAt;
    internal KeySession(BonusGearKeyboardRouter r){router=r;}
    // Called under the sender lock on the force worker. Never replay a held
    // gear or sequential stroke with a replacement key on save.
    internal void ApplyBindings(KeyMap next){
        if(next==null||ReferenceEquals(router.Map,next))return;
        bool changed=!System.Linq.Enumerable.SequenceEqual(router.Map.Codes,next.Codes);
        if(changed){
            router.Enable(); // flush old output and wait for physical neutral
            savedPhysical=savedLogical=0;
        }
        router.Map=next;
    }
    internal string Status=>state==State.Away?"waiting for foreground game":state==State.Paused?"paused":
        state==State.Menu?"menu • "+router.OutputState:savedLogical!=0?"resuming":router.OutputState;
    internal void Update(uint pid,State next,long now,bool seq,int gear,bool neutral,double speed,bool valid,
                         bool retry,bool flushed,bool sameWindow){
        if(pid==0)next=State.Away;
        bool different=pid!=0&&lastGame!=0&&pid!=lastGame;
        if(pid!=0)lastGame=pid;
        if(different||state!=next){
            // Keep the original logical key, including the shared sixth/reverse choice.
            if(different||seq)savedLogical=0;
            else if(router.HeldLogical!=0){
                savedLogical=router.HeldLogical;
                savedPhysical=router.Physical;
            }
            router.Enable();
            state=next;
            DriverEvents.Record("keyboard • "+state+(savedLogical==0?"":" • H gear pending"));
            resumeAt=now+150;
        }
        if(gear!=savedPhysical||neutral)savedLogical=0;
        if(state==State.Away||state==State.Paused)return;
        if(retry)router.AfterDelay(seq,gear,flushed,sameWindow,speed,valid);
        else if(flushed)router.Enable();
        if(savedLogical!=0){
            if(state==State.Drive&&now>=resumeAt){
                router.Restore(gear,savedLogical);
                DriverEvents.Record("keyboard • H gear reassertion requested");
                savedLogical=0;
            }
            return;
        }
        router.Tick();
        if(seq)router.Stroke(gear,neutral,router.Map[9],router.Map[10]);
        else router.OnGear(gear,speed,valid,neutral,state==State.Drive&&!retry&&!flushed?now:-1);
    }
 }
}
