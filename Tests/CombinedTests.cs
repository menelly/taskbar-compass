using System;using System.IO;using System.Reflection;using System.Linq;using System.Windows.Forms;
namespace CompassBar {
static class CombinedTests {
 [STAThread] static int Main(){
  string root=Path.GetDirectoryName(Application.ExecutablePath);
  try{
   Application.EnableVisualStyles();
   int petChecks=PetExpansionTests.Run(root);Console.WriteLine("PASS: "+petChecks+" pet/economy/migration/name checks");
   int rewardChecks=CheckoffRewardTests.Run(root);Console.WriteLine("PASS: "+rewardChecks+" check-off reward/restart/failure/active-taskbar checks");
   ReminderTests.Run();Console.WriteLine("PASS: Daydice collision and scheduling checks");
   var method=typeof(RensGroupsTests).GetMethod("Main",BindingFlags.Static|BindingFlags.NonPublic);
   int code=(int)method.Invoke(null,new object[0]);if(code!=0)throw new Exception("Ace's group regression checks failed");
   var integration=typeof(IntegrationTests).GetMethod("Main",BindingFlags.Static|BindingFlags.NonPublic);
   code=(int)integration.Invoke(null,new object[]{new string[0]});
   if(code!=0)throw new Exception(File.ReadAllText(Path.Combine(root,"integration-validation.txt")));
   var wallet=new PetWallet();wallet.Coins=10000;wallet.Owned[3]=true;
   using(var shop=new PetShop(wallet,delegate{})){
    var cards=(FlowLayoutPanel)typeof(PetShop).GetField("cards",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(shop);
    if(cards.Controls.Count!=10)throw new Exception("All ten pet cards must exist");
    var buttons=(Button[])typeof(PetShop).GetField("rename",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(shop);
    if(!buttons[0].Enabled||!buttons[3].Enabled||buttons[9].Enabled)throw new Exception("Pet rename eligibility incorrect");
   }
   using(var name=new PetNameWindow(wallet,3,delegate{})){
    if(!name.Controls.OfType<GlassTextBox>().Any())throw new Exception("Pet naming must use translucent input");
   }
   Console.WriteLine("PASS: hidden UI construction, ten shop cards and translucent naming input");
   File.WriteAllText(Path.Combine(root,"combined-validation.txt"),"PASS: "+petChecks+" pet/economy/name/migration checks; "+rewardChecks+" check-off reward/restart/failure/active-taskbar checks; Ace's group tests; Daydice integration and scheduling; ten-card shop and name dialog construction. No native taskbar replacement or visible appbar test was performed.");
   return 0;
  }catch(Exception error){Console.Error.WriteLine(error);File.WriteAllText(Path.Combine(root,"combined-validation.txt"),error.ToString());return 1;}
  finally{DaydiceIntegration.Stop();}
 }
}
}
