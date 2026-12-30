using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using SimHub.Plugins;
using SimHub.Plugins.OutputPlugins.GraphicalDash;

namespace ShiftLab {
 public sealed partial class Host {
    volatile Card displayed;
    DispatcherTimer cardTimer;
    Action closeCard;
    Action<bool> setShown;
    bool primed;
    const string DashboardName="ShiftLab AB9 Status";
    void PrimeDashboard(){
        if(primed||ended)return;
        primed=true;
        try{DisplayDashboard(false);}
        catch(Exception e){LogDisplayError(e);}
    }
    volatile Observation watching;
    long hideAt;
    void RegisterDisplay(){
        this.AttachDelegate("ShiftLab.OverlaySelector",()=>displayed!=null&&watching?.preview!=null);
        this.AttachDelegate("ShiftLab.OverlayOdd",()=>watching?.preview?.row.Length%2==1);
        for(int column=0;column<6;column++){
            int slot=column;
            string key="ShiftLab.OverlayTile"+slot;
            int Id(){
                var p=watching?.preview;
                if(p==null)return slot==0?displayed?.layout??-1:-1;
                return p.At(slot);
            }
            Layout Pattern(){int id=Id();return Layout.Supported(id)?Layout.All[id]:null;}
            bool Chosen(){var p=watching?.preview;return p==null||p.target==Id();}
            this.AttachDelegate(key+"Visible",()=>Pattern()!=null);
            this.AttachDelegate(key+"Current",()=>watching?.preview?.source==Id());
            this.AttachDelegate(key+"Selected",()=>watching?.preview!=null&&Chosen());
            this.AttachDelegate(key+"Label",()=>Id()==Layout.Seq?"SEQ":Pattern()?.Name??"");
            this.AttachDelegate(key+"Ink",()=>Chosen()?"#FF38DEDD":"#FF91AAB9");
            this.AttachDelegate(key+"Text",()=>Chosen()?"#FFFFFFFF":"#FFADC1CD");
            this.AttachDelegate(key+"Seq",()=>Id()==Layout.Seq);
            this.AttachDelegate(key+"Wide",()=>Pattern()?.Slots.Length==8);
            this.AttachDelegate(key+"Progress",()=>Chosen()?RemainingWidth():0.0);
            for(int gate=0;gate<8;gate++){
                int g=gate;
                char Gear(){
                    var pattern=Pattern();
                    return pattern==null||pattern==Layout.All[Layout.Seq]||g>=pattern.Slots.Length?'X':pattern.Slots[g];
                }
                this.AttachDelegate(key+"Gate"+g,()=>Gear()!='X');
                this.AttachDelegate(key+"Tip"+g,()=>Gear()=='R'?"#FFFFB44C":Chosen()?"#FF38DEDD":"#FF91AAB9");
            }
        }
        this.AttachDelegate("ShiftLab.OverlayVisible",()=>displayed!=null);
        this.AttachDelegate("ShiftLab.OverlayState",()=>displayed?.line??"");
        this.AttachDelegate("ShiftLab.OverlayDetail",()=>displayed?.detail??"");
        this.AttachDelegate("ShiftLab.OverlayColour",()=>displayed?.colour??"#FF36DAD8");
    }
    partial void ShowObservation(Observation observation){
        try{
            var ui=Application.Current?.Dispatcher;
            if(ended||ui==null||ui.HasShutdownStarted)return;
            ui.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
                if(ended||Suspended||observation.preview!=null&&observation.preview!=System.Threading.Volatile.Read(ref pendingPreview))return;
                try{
                    watching=observation;
                    hideAt=0;
                    if(cardTimer==null){
                        cardTimer=new DispatcherTimer(DispatcherPriority.Background);
                        cardTimer.Interval=TimeSpan.FromMilliseconds(80);
                        cardTimer.Tick+=(s,e)=>UpdateCard();
                    }
                    cardTimer.Start();
                    UpdateCard();
                    if(displayed!=null){
                        try{DisplayDashboard(true);}
                        catch(Exception error){LogDisplayError(error);}
                        hideAt=0;
                    }
                }catch(Exception e){LogDisplayError(e);Dismiss();}
            }));
        }catch(Exception e){LogDisplayError(e);}
    }
    void LogDisplayError(Exception e)=>DriverEvents.Record("Dash Studio overlay • "+e.GetBaseException().Message);
    // Only the SimHub UI dispatcher touches the dashboard. No global layout,
    // editor, persistence, foreground activation or external overlay process.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    void DisplayDashboard(bool show){
        string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DashTemplates",DashboardName,DashboardName+".djson");
        if(setShown!=null){setShown(show);return;}
        if(ExternalDashboard(null,file)){
            DriverEvents.Record("Dash Studio overlay • using SimHub layout");
            return;
        }
        if(!File.Exists(file))throw new FileNotFoundException("Missing DashTemplates folder for "+DashboardName);
        var settings=GraphicalDashPlugin.GetSettings();
        if(settings==null)throw new InvalidOperationException("Enable Dash Studio");
        var model=EditorModel.LoadFromFile(file,false,"ShiftLab.AB9.Status");
        var position=DefaultPosition();
        try{
            var saved=SavedPosition(settings);
            if(saved.HasValue)position=saved.Value;
            DriverEvents.Record($"Dash Studio overlay • {(saved.HasValue?"saved":"default")} position {position}");
        }catch(Exception e){LogDisplayError(e);}
        var parameters=new DashboardRunParameters{
            IsOverlay=true,UseTransparency=true,TopMost=true,NoWindowActivate=true,
            ShowTopMostButton=false,Position=position
        };
        var controller=EditorModel.CreateDashboardWindow(model,parameters);
        Action close=()=>controller.Close();
        closeCard=close;
        controller.Closed+=(sender,reason)=>{
            if(closeCard==close){closeCard=null;setShown=null;primed=false;}
        };
        try{
            controller.Show();
            setShown=visible=>{
                bool own=visible&&!ExternalDashboard(controller,file);
                controller.WindowVisible=own;
                DriverEvents.Record("Dash Studio overlay • "+(own?"shown":visible?"using SimHub layout":"hidden"));
            };
            setShown(show);
            DriverEvents.Record("Dash Studio overlay • controller created");
        }catch{
            setShown=null;closeCard=null;
            try{close();}catch(Exception e){LogDisplayError(e);}
            throw;
        }
    }
    static bool ExternalDashboard(DashWindowController ours,string path){
        return DashWindowController.GetAllControllers().Any(c=>c!=ours&&c.IsOverlay&&
            string.Equals(c.CurrentModel?.FileName,path,StringComparison.OrdinalIgnoreCase));
    }
    static Rect DefaultPosition(){
        double w=SystemParameters.PrimaryScreenWidth,h=SystemParameters.PrimaryScreenHeight;
        const double designWidth=360,designHeight=78;
        double width=Math.Min(designWidth,Math.Min(.9*w,.9*h*designWidth/designHeight));
        double inset=OverlayInset(w,h);
        return new Rect(Math.Round(w-width-inset),inset,width,width*designHeight/designWidth);
    }
    static Rect? SavedPosition(GraphicalDashPluginListModel settings){
        var desktop=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
        Rect? Unique(System.Collections.Generic.IEnumerable<OverlayLayout> layouts){
            var positions=layouts.Where(l=>l!=null).SelectMany(l=>l.OverlayLayoutParts)
                .Where(p=>p.Placed&&string.Equals(p.DashboardName,DashboardName,StringComparison.OrdinalIgnoreCase))
                .Select(p=>p.PositionRect).Where(r=>r.HasValue&&r.Value.Width>0&&r.Value.Height>0&&desktop.Contains(r.Value))
                .Distinct().Take(2).ToArray();
            return positions.Length==1?positions[0]:null;
        }
        return Unique(new[]{settings.AutoStartLayoutCurrentGame})??Unique(settings.OverlayLayouts);
    }
    partial void ScheduleSelection(Preview p){
        var ui=Application.Current?.Dispatcher;
        if(ui==null||ui.HasShutdownStarted){CancelPreview();return;}
        // Separate from the dashboard refresh. Expired or superseded callbacks do nothing.
        var timer=new DispatcherTimer(DispatcherPriority.Normal,ui);
        timer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,p.due-clock.ElapsedMilliseconds));
        timer.Tick+=(s,e)=>{
            timer.Stop();
            try{CommitSelection(p);}catch(Exception ex){DriverEvents.Record("Favourite change • "+ex.Message);}
        };
        timer.Start();
    }
    void UpdateCard(){
        try{
            if(ended||watching==null){Dismiss();return;}
            var p=watching.preview;
            if(p!=null){
                var pending=System.Threading.Volatile.Read(ref pendingPreview);
                if(pending!=p){if(pending==null)Dismiss();return;}
                if(!ValidPreview(p)){System.Threading.Interlocked.CompareExchange(ref pendingPreview,null,p);Dismiss();return;}
            }
            var next=Describe(watching);
            var old=displayed;
            long now=clock.ElapsedMilliseconds;
            if(old==null||old.layout!=next.layout||old.line!=next.line||old.detail!=next.detail||old.colour!=next.colour){
                displayed=next;
                hideAt=0;
                DriverEvents.Record("Dash Studio overlay • "+(Layout.Supported(next.layout)?Layout.All[next.layout].Name:"Unknown layout")+" • "+next.line);
            }
            if(next.duration>0){
                if(hideAt==0)hideAt=now+next.duration;
                if(now>=hideAt)Dismiss();
            }
        }catch(Exception e){LogDisplayError(e);Dismiss();}
    }
    void Dismiss(){
        displayed=null;
        watching=null;
        cardTimer?.Stop();
        try{setShown?.Invoke(false);}catch(Exception e){LogDisplayError(e);}
        if(ended){
            var close=closeCard;closeCard=null;setShown=null;
            try{close?.Invoke();}catch(Exception e){LogDisplayError(e);}
        }
    }
    void EndDisplay(){
        CancelPreview();
        displayed=null;
        try{Application.Current?.Dispatcher.BeginInvoke(new Action(Dismiss));}
        catch(Exception e){LogDisplayError(e);}
    }
 }
}
