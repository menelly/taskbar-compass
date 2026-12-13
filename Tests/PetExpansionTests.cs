using System;using System.IO;using System.Linq;using System.Globalization;
namespace CompassBar {
static class PetExpansionTests {
 static int checks;
 static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static void Fails(Action action,string message){try{action();}catch(InvalidOperationException){checks++;return;}throw new Exception(message);}
 public static int Run(string root){
  string previous=Preferences.Folder;Preferences.Folder=Path.Combine(root,"pet-fixture");Directory.CreateDirectory(Preferences.Folder);
  try{
   Check(Pet.All.Length==10,"Ten pets must be available");
   Check(Pet.All[3].Species=="Penguin"&&Pet.All[3].Price==50m,"Penguin price/species");
   Check(Pet.All[9].Species=="Dragon"&&Pet.All[9].Price==400m,"Dragon price/species");
   Check(Pet.All[0].Name=="Bert"&&Pet.All[1].Name=="Bark"&&Pet.All[2].Name=="Sulverster","Legacy indexes changed");
   foreach(var pet in Pet.All){Check(pet.Price<=pet.BasePrice/3m&&pet.BasePrice/3m-pet.Price<.01m,"Price must be exactly one-third, rounded down to a cent");}
   var earn=new PetWallet();for(int i=0;i<36;i++)earn.Earn(5,false);
   Check(Math.Abs(earn.Coins-1m)<.000000000000001m,"Active earning must be one coin per 180 seconds");
   decimal before=earn.Coins;for(int i=0;i<720;i++)earn.Earn(5,true);
   Check(earn.Coins==before,"AFK must earn zero coins");
   earn.Earn(600,false);earn.Earn(-1,false);earn.Earn(Double.NaN,false);earn.Earn(Double.PositiveInfinity,false);
   Check(earn.Coins==before,"Sleep/invalid elapsed time must not generate coins");
   string file=Path.Combine(Preferences.Folder,"pets.txt");string[] old={"2500.75","1,1,1","2","7,8,9"};File.WriteAllLines(file,old);
   var wallet=new PetWallet();wallet.Load();
   Check(wallet.Coins==2500.75m&&wallet.Equipped==2&&wallet.Owned.Take(3).All(x=>x),"Legacy coins/unlocks/equipped pet must migrate");
   Check(wallet.Snacks.Take(3).SequenceEqual(new[]{7,8,9})&&wallet.Owned.Skip(3).All(x=>!x),"Migration must preserve snacks and leave new pets locked");
   wallet.Save();Check(File.ReadAllLines(file+".bak").SequenceEqual(old),"Migration must retain original save backup");
   wallet.Select(3);Check(wallet.Owned[3]&&wallet.Equipped==3&&wallet.Coins==2450.75m,"Penguin purchase must deduct 50 coins once");
   wallet.Select(0);wallet.Select(3);Check(wallet.Coins==2450.75m,"Re-equipping must be free");
   wallet.Rename(3,"Captain Waddles");wallet.Rename(0,"Bean");
   var loaded=new PetWallet();loaded.Load();Check(loaded.CurrentName=="Captain Waddles"&&loaded.DisplayName(0)=="Bean"&&loaded.Coins==wallet.Coins,"Names and balance must persist separately");
   loaded.Rename(3,"Lord, Waddles \U0001F427");var unicode=new PetWallet();unicode.Load();Check(unicode.CurrentName=="Lord, Waddles \U0001F427","Unicode and commas must roundtrip safely");
   unicode.Rename(3,"");Check(unicode.CurrentName=="Pippin","Blank name resets the default");
   Fails(()=>unicode.Rename(4,"Locked"),"Locked pet rename must be rejected");
   Fails(()=>unicode.Rename(3,new String('a',25)),"Long names must be rejected");
   Fails(()=>unicode.Rename(3,"line\nbreak"),"Control characters must be rejected");
   Check(PetWallet.CleanName("  Waddles  ")=="Waddles","Names should trim spaces");
   before=unicode.Coins;int equipped=unicode.Equipped,snacks=unicode.Snacks[equipped];
   string real=Preferences.Folder,bad=Path.Combine(root,"not-a-directory");File.WriteAllText(bad,"fixture");Preferences.Folder=bad;
   try{try{unicode.Select(4);throw new Exception("Purchase should fail when save fails");}catch(IOException){}
       Check(unicode.Coins==before&&!unicode.Owned[4]&&unicode.Equipped==equipped,"Failed purchase must roll back all state");
       try{unicode.Rename(3,"Unsaved");throw new Exception("Rename should fail when save fails");}catch(IOException){}
       Check(unicode.CurrentName=="Pippin","Failed rename must restore previous name");
       try{unicode.Feed();throw new Exception("Feeding should fail when save fails");}catch(IOException){}
       Check(unicode.Snacks[equipped]==snacks,"Failed feeding must roll back");
   }finally{Preferences.Folder=real;}
   unicode.Save();File.WriteAllText(file,"broken save");var recovered=new PetWallet();recovered.Load();
   Check(recovered.Coins==before&&recovered.Owned[3],"Corrupt primary must recover a valid backup");recovered.Save();
   Check(File.ReadAllLines(file).Length==6&&File.ReadAllLines(file+".bak").Length>=4,"Recovery must not overwrite backup with corruption");
   return checks;
  }finally{Preferences.Folder=previous;}
 }
}
}
