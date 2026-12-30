// Only an explicit logo click can change the persisted, global connection preference.
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace ShiftLab {
 public sealed partial class Host {
    volatile bool powerOff,powerBusy;
    bool Suspended=>powerOff||powerBusy;
    void ConnectDevice(){
        var session=configurationPort; // late callbacks cannot reserve a replacement session
        ThreadPool.QueueUserWorkItem(_=>session.Reserve());
        ScheduleStartup();
    }
    bool OwnsVisibility()=>File.Exists(Path.Combine(Path.GetDirectoryName(keepPath),"baseline.txt"));
    void ReleaseForDisable(){
        var old=worker;
        if(old!=null&&old.IsAlive&&!old.Join(3500))
            throw new InvalidOperationException("Still waiting for the device to stop. Check the lever and try again.");
        if(ended||Busy||connected||blocked||recovering||visibilityUnsafe||Volatile.Read(ref claimed)!=0)
            throw new InvalidOperationException("Release unconfirmed. Check ShiftLab status before switching applications.");
        if(OwnsVisibility()){
            if(!Allowed()||GameOpen())throw new InvalidOperationException("Close the game to restore AB9 visibility.");
            bool attempted=false;
            try{
                // Use the same helper and named permit, without changing auto-hide consent.
                visibilityState=RunVisibilityTool(true,true,ref attempted);
                if(visibilityState!=10)throw new InvalidOperationException("Visibility restore was not confirmed. Check the AB9 visibility report.");
                visibilityText="Visible • restored for other applications";
            }catch{if(attempted)visibilityUnsafe=true;throw;}
        }
        if(ended)return;
        configurationPort.Dispose();
        if(configurationPort.CloseFailed)throw new InvalidOperationException("COM release unconfirmed. Exit SimHub before using the AB9 elsewhere.");
    }
    async Task TogglePower(Window owner){
        if(ended||powerBusy||visibilityBusy||(!powerOff&&!visibilityStarted))return;
        if(!powerOff&&OwnsVisibility()&&GameOpen()){
            MessageBox.Show(owner,"Close the game first so ShiftLab can restore AB9 visibility.","ShiftLab AB9");
            return;
        }
        powerBusy=true;
        try{
            if(powerOff){
                prefs.SaveDisabled(false);
                configurationPort=BaseSetup.NewSession();
                nextProbe=0;lastSample=null;guideNotice="";interruption="";baseStatus="";
                resetNeeded=false;stalled=false;cancel=false;
                visibilityStarted=false;visibilityState=0;visibilityText="Waiting for startup check";
                status="Connecting AB9 • forces off";
                powerOff=false;monitorWanted=true;
                ConnectDevice();
                InstallWatcher();
                StartPedals();
                DriverEvents.Record("ShiftLab enabled • monitoring only");
            }else{
                monitorWanted=false;
                lock(buttonGate){queued=null;CancelPreview();}
                Stop();Dismiss();
                await Task.Run((Action)ReleaseForDisable);
                if(ended)return;
                prefs.SaveDisabled(true);
                powerOff=true;StartPedals();
                startupTimer?.Dispose();
                CloseInputWindow();
                DriverEvents.Record("ShiftLab disabled • AB9 released");
            }
        }catch(Exception ex){
            DriverEvents.Record("Power change failed • "+ex.Message);
            if(!ended){
                if(!powerOff&&!blocked&&!recovering&&!visibilityUnsafe&&!configurationPort.CloseFailed){
                    if(configurationPort.Disposed)configurationPort=BaseSetup.NewSession();
                    monitorWanted=true;nextProbe=0;
                }
                MessageBox.Show(owner,ex.Message,"ShiftLab power change incomplete",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }finally{powerBusy=false;if(!ended&&!powerOff&&pedalConfig.axes)pedalTimer?.Start();}
    }
 }
}
