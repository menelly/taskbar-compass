using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Web.Script.Serialization;
namespace CompassBar {
static class CheckoffRewardTests {
 static int checks;
 static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static void Reject(Action action,string message){try{action();}catch(InvalidOperationException){checks++;return;}throw new Exception(message);}
 public static int Run(string root){
  string old=Preferences.Folder;Preferences.Folder=Path.Combine(root,"checkoff-wallet");Directory.CreateDirectory(Preferences.Folder);
  try{
   var json=new JavaScriptSerializer();string file=Path.Combine(root,"checkoff-goals.json");
   var prefs=new global::Preferences();
   for(int i=0;i<4;i++)prefs.Goals.Add(new global::Goal{Id="reward-goal-"+i,Title="Reminder "+i,Fixed=false,Start=0,End=1439,Count=1,Due=new List<DateTime>{i==3?DateTime.Now.AddDays(1):DateTime.Now.AddMinutes(-3+i)}});
   File.WriteAllText(file,json.Serialize(prefs));
   var wallet=new PetWallet();wallet.Coins=12m;wallet.Save();bool active=false;
   DaydiceIntegration.StartWithFile(file);DaydiceIntegration.AttachRewards(wallet,delegate{return active;},delegate{});
   var saved=json.Deserialize<global::Preferences>(File.ReadAllText(file));var entries=saved.Reminders.OrderBy(r=>r.Due).ToArray();
   Reject(()=>DaydiceIntegration.Window.CompleteReminder(entries[0].Id),"Setup-only must not mint coins");
   Check(wallet.Coins==12m,"Inactive checkoff changed coins");
   active=true;DaydiceIntegration.Window.RefreshRewardState();
   Check(DaydiceIntegration.Window.CompleteReminder(entries[0].Id)==5&&wallet.Coins==17m,"An active checkoff must pay exactly five coins");
   Check(DaydiceIntegration.Window.CompleteReminder(entries[0].Id)==0&&wallet.Coins==17m,"Repeated checkoff paid twice");
   Reject(()=>DaydiceIntegration.Window.CompleteReminder(entries[3].Id),"Future checkoff should be rejected");
   Reject(()=>DaydiceIntegration.Window.CompleteReminder("not-real"),"Unknown checkoff should be rejected");
   Check(wallet.GrantReminderReward(entries[1].Id)==5,"Fixture interrupted reward");decimal balance=wallet.Coins;
   Check(DaydiceIntegration.Window.CompleteReminder(entries[1].Id)==0&&wallet.Coins==balance,"Recovery after a wallet-first save must not pay again");
   using(var locked=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
    try{DaydiceIntegration.Window.CompleteReminder(entries[2].Id);throw new Exception("Fixture must block Daydice save");}catch(IOException){}
   }
   Check(wallet.Coins==balance+5m,"Wallet must persist a single reward before the interrupted completion save");
   Check(DaydiceIntegration.Window.CompleteReminder(entries[2].Id)==0&&wallet.Coins==balance+5m,"Retry after completion save failure paid twice");
   DaydiceIntegration.Stop();
   var reloaded=new PetWallet();reloaded.Load();
   Check(reloaded.Coins==wallet.Coins&&reloaded.GrantReminderReward(entries[0].Id)==0,"Reward ledger must survive restarts");
   DaydiceIntegration.StartWithFile(file);DaydiceIntegration.AttachRewards(reloaded,delegate{return active;},delegate{});
   Check(DaydiceIntegration.Window.CompleteReminder(entries[0].Id)==0,"Completed checkbox must survive restarts");
   active=false;
   Reject(()=>DaydiceIntegration.Window.CompleteReminder(entries[3].Id),"Stopped Compass must reject checkoffs");
   DaydiceIntegration.DetachRewards(reloaded);
   saved=json.Deserialize<global::Preferences>(File.ReadAllText(file));Check(saved.Reminders.Count(r=>r.Completed)==3,"Completion history did not persist");
   DaydiceIntegration.Stop();
   using(var standalone=new global::Daydice(file,false)){
    Reject(()=>standalone.CompleteReminder(entries[3].Id),"Standalone Daydice must not award Compass coins");
   }
   string good=Preferences.Folder,bad=Path.Combine(root,"reward-not-directory");File.WriteAllText(bad,"fixture");Preferences.Folder=bad;decimal before=reloaded.Coins;
   try{try{reloaded.GrantReminderReward("failed-save-reward");throw new Exception("Reward save should fail");}catch(IOException){}Check(reloaded.Coins==before,"Failed reward save did not roll back");}finally{Preferences.Folder=good;}
   Check(reloaded.GrantReminderReward("failed-save-reward")==5,"Failed reward save incorrectly consumed its ID");
   return checks;
  }finally{DaydiceIntegration.Stop();Preferences.Folder=old;}
 }
}
}
