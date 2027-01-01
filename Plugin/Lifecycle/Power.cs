// Only an explicit logo click can change the persisted, global connection preference.
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace ShiftLab {
 public sealed partial class PluginSession {
    volatile bool powerOff,powerBusy;
    bool Suspended=>powerOff||powerBusy;
    void ConnectDevice(){
        if(virtualOutput==null){
            virtualOutput=new ControllerOutput(SimHubButtons.Open,RequestInstall);
        }
        var session=configurationPort; // late callbacks cannot reserve a replacement session
        ThreadPool.QueueUserWorkItem(_=>session.Reserve());
        ScheduleStartup();
    }
    void ReleaseForDisable(){
        var old=worker;
        if(old!=null&&old.IsAlive&&!old.Join(3500))
            throw new InvalidOperationException("Still waiting for the device to stop. Check the lever and try again.");
        if(ended||Busy||connected||blocked||recovering||Volatile.Read(ref claimed)!=0)
            throw new InvalidOperationException("Release unconfirmed. Check ShiftLab status before switching applications.");
        if(ended)return;
        configurationPort.Dispose();
        if(configurationPort.CloseFailed)throw new InvalidOperationException("COM release unconfirmed. Exit SimHub before using the AB9 elsewhere.");
    }
    async Task TogglePower(Window owner){
        if(ended||powerBusy||visibilityBusy||(!powerOff&&!visibilityStarted))return;
        powerBusy=true;
        try{
            if(powerOff){
                prefs.SaveDisabled(false);
                configurationPort=BaseSetup.NewSession();
                nextProbe=0;lastSample=null;guideNotice="";interruption="";baseStatus="";
                resetNeeded=false;stalled=false;cancel=false;
                visibilityStarted=visibilityUnsafe=awaitingBase=false;visibilityText="Waiting for startup check";
                status="Connecting AB9 • forces off";
                registration.installAttempted=false;registration.setupError="";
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
                CloseController();
                prefs.SaveDisabled(true);
                RestoreVisibility();
                powerOff=true;StartPedals();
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
