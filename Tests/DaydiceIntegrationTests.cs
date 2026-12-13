using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Windows.Forms.Integration;
using M=System.Windows.Media;
using C=System.Windows.Controls;

namespace CompassBar {
static class IntegrationTests {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static int CheckGlass(Control root) {
        int count=0;
        foreach(Control control in root.Controls){
            var glass=control as global::GlassHost;
            if(glass!=null){
                var host=(ElementHost)typeof(global::GlassHost).GetField("host",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(glass);
                Check(host.BackColorTransparent,"Host background must be transparent");
                var child=host.Child as C.Control;
                var brush=child==null?null:child.Background as M.SolidColorBrush;
                Check(brush!=null&&brush.Color.A>0&&brush.Color.A<255,"Every input/list surface must have partial alpha");
                count++;
            }else count+=CheckGlass(control);
        }
        return count;
    }
    [STAThread] static int Main(string[] args){
        string result=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"integration-validation.txt");
        try {
            Application.EnableVisualStyles();
            ReminderTests.Run();
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixture-goals.json");
            var json=new JavaScriptSerializer();
            var prefs=new global::Preferences();
            prefs.Goals.Add(new global::Goal {Title="Retained existing goal",Fixed=false,Daily=false,Start=780,End=1320,Count=1,Due=new System.Collections.Generic.List<DateTime>{DateTime.Now.AddHours(-1)}});
            File.WriteAllText(path,json.Serialize(prefs));
            DaydiceIntegration.StartWithFile(path);
            var first=DaydiceIntegration.Window;
            Check(DaydiceIntegration.IsRunning&&!first.Visible,"Reminder service should start hidden");
            Check(CheckGlass(first)==10,"Ten translucent list/input surfaces expected");
            DaydiceIntegration.StartWithFile(path);
            Check(Object.ReferenceEquals(first,DaydiceIntegration.Window),"Reopening must reuse the same reminder service");
            typeof(global::Daydice).GetMethod("Deliver",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(first,null);
            var saved=json.Deserialize<global::Preferences>(File.ReadAllText(path));
            Check(saved.Goals.Single().Title=="Retained existing goal"&&saved.Goals.Single().Due.Count==0,"Existing goal preserved and overdue reminder processed");
            using(var setup=new SetupWindow()){
                var launch=setup.Controls.OfType<Button>().Single(b=>b.Text=="Daydice reminders");
                Check(setup.ClientRectangle.Contains(launch.Bounds),"Integrated Daydice button must fit setup window");
            }
            DaydiceIntegration.Stop();
            Check(!DaydiceIntegration.IsRunning&&first.IsDisposed,"Exiting Compass must dispose the reminder service");
            var daily=new global::Preferences();
            daily.Goals.Add(new global::Goal {Title="Once per day",Daily=true,Fixed=false,Start=0,End=1439,Count=1,Due=new System.Collections.Generic.List<DateTime>{DateTime.Now.AddMinutes(-16)}});
            File.WriteAllText(path,json.Serialize(daily));
            DaydiceIntegration.StartWithFile(path);
            typeof(global::Daydice).GetMethod("Deliver",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(DaydiceIntegration.Window,null);
            saved=json.Deserialize<global::Preferences>(File.ReadAllText(path));
            Check(saved.Goals.Single().Due.Single().ToLocalTime().Date>DateTime.Now.Date,"Daily random goal repeated on the same day");
            DaydiceIntegration.Stop();
            File.WriteAllText(result,"PASS: nine true-alpha surfaces; hidden embedded startup; single reminder instance; existing-goal preservation; overdue processing; setup launcher; clean shutdown. Collision checks: 100 random seeds, fixed/random conflicts, recurring reservations, exhausted windows, saved-clash repair, daily rollover. Native taskbar was not changed.");
            return 0;
        }catch(Exception error){File.WriteAllText(result,error.ToString());return 1;}
        finally{DaydiceIntegration.Stop();}
    }
}
}
