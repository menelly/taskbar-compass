// Checks for RensGroups.cs. These open NO windows and touch nothing on screen: they only call the
// sorting, naming and saving code. Run with Tests\RunRensGroupsTests.ps1.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace CompassBar {
static class RensGroupsTests {
 static int failures;
 static void Check(bool ok,string what){Console.WriteLine((ok?"PASS  ":"FAIL  ")+what);if(!ok)failures++;}

 [STAThread] static int Main(){
  // ── stacks ──
  Dictionary<IntPtr,string> program=new Dictionary<IntPtr,string>{
   {new IntPtr(1),"c:\\chrome.exe"},{new IntPtr(2),"c:\\notepad.exe"},{new IntPtr(3),"c:\\chrome.exe"},
   {new IntPtr(4),"process:windowsterminal"},{new IntPtr(5),""},{new IntPtr(6),"process:windowsterminal"},{new IntPtr(7),"c:\\chrome.exe"},{new IntPtr(8),""}};
  var stacks=RensGroups.Stacks(program.Keys,w=>program[w]);
  Check(stacks.Count==2,"two programs have 2+ windows, so there are two stacks");
  Check(stacks[0].Key=="c:\\chrome.exe"&&stacks[0].Value.Select(w=>w.ToInt32()).SequenceEqual(new[]{1,3,7}),"Chrome's three windows share one stack, in the order they were seen");
  Check(stacks[1].Key=="process:windowsterminal"&&stacks[1].Value.Count==2,"the two terminals share one stack");
  Check(!stacks.Any(s=>s.Key=="c:\\notepad.exe"),"a program with ONE window is not stacked");
  Check(!stacks.Any(s=>s.Key==""),"windows we know nothing about are never lumped together");
  Check(RensGroups.Stacks(new IntPtr[0],w=>"x").Count==0,"no windows, no stacks");
  Check(RensGroups.StackName("c:\\program files\\google\\chrome.exe")=="chrome"&&RensGroups.StackName("process:windowsterminal")=="windowsterminal","stack names are the plain program name");

  // ── counts and labels ──
  Check(RensGroups.CountText(0)==""&&RensGroups.CountText(1)==""&&RensGroups.CountText(2)=="2"&&RensGroups.CountText(9)=="9"&&RensGroups.CountText(10)=="9+"&&RensGroups.CountText(40)=="9+","the badge shows nothing below 2 and 9+ above 9");
  Check(RensGroups.OpenLabel("Chrome",0)=="Chrome"&&RensGroups.OpenLabel("Chrome",3).Contains("3 open"),"a group menu line says how many windows are open");
  Check(RensGroups.Short("  ",10)=="(untitled window)"&&RensGroups.Short("short",10)=="short"&&RensGroups.Short(new string('a',100),20).Length==20,"long window titles are cut to fit, empty ones get a name");

  // ── websites and folders ──
  Check(RensGroups.CleanWebAddress("chaosconnector.com")=="https://chaosconnector.com/","a bare site name becomes an https address");
  Check(RensGroups.CleanWebAddress(" http://localhost:8080/x ")=="http://localhost:8080/x","http and localhost are allowed");
  foreach(string bad in new[]{"","   ","not a site","file:///c:/windows/system32/calc.exe","javascript:alert(1)","ftp://example.com","nodots"})
   Check(RensGroups.CleanWebAddress(bad)==null,"refused as a website: \""+bad+"\"");
  // A program name typed into the WEBSITE box becomes a web address, so it can only ever open a browser, never the program.
  Check(RensGroups.CleanWebAddress("calc.exe ")=="https://calc.exe/","a program name typed as a website stays a website");
  Check(RensGroups.IsWeb("HTTPS://x.com")&&!RensGroups.IsWeb("c:\\x.exe")&&!RensGroups.IsWeb(null),"only http(s) counts as a website");
  Check(RensGroups.NiceName("https://www.chaosconnector.com/")=="chaosconnector.com","a website is named by its site, without www");
  Check(RensGroups.NiceName("https://example.com/trial/example.html?x=1|2")=="example.com/trial/example.html","odd characters in an address do not break the name");
  Check(RensGroups.NiceName("C:\\Program Files\\Google\\chrome.exe")=="chrome","a program is still named the way the original code named it");
  string temp=Path.Combine(Path.GetTempPath(),"RensGroupsTests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Path.Combine(temp,"My Folder"));
  try{
   Check(RensGroups.IsFolder(Path.Combine(temp,"My Folder"))&&RensGroups.NiceName(Path.Combine(temp,"My Folder")+"\\")=="My Folder","a folder is named by its own name, trailing slash or not");
   PinnedApp site=new PinnedApp("https://chaosconnector.com/trial/?door=check|x");PinnedApp folder=new PinnedApp(Path.Combine(temp,"My Folder"));
   Check(site.Target==""&&folder.Target=="","links have no program file, so they never swallow windows");
   using(Bitmap icon=site.GetIcon())Check(icon.Width==32,"a website gets the drawn globe icon");

   // ── a group holding a program, a website and a folder survives saving and loading ──
   Preferences.Folder=temp;Preferences.Groups.Clear();
   AppGroup g=new AppGroup{Name="Mixed | bag"};g.Apps.Add(new PinnedApp("C:\\Windows\\notepad.exe"));g.Apps.Add(site);g.Apps.Add(folder);Preferences.Groups.Add(g);
   Preferences.SaveGroups();Preferences.StackWindows=false;Preferences.SaveStacking();Preferences.Load();
   AppGroup back=Preferences.Groups.SingleOrDefault();
   Check(back!=null&&back.Name=="Mixed | bag"&&back.Apps.Select(a=>a.Path).SequenceEqual(new[]{"C:\\Windows\\notepad.exe",site.Path,folder.Path}),"program + website + folder come back exactly, in order");
   Check(!Preferences.StackWindows,"switching stacking off is remembered");
   File.Delete(Path.Combine(temp,"stacking.txt"));Preferences.Load();Check(Preferences.StackWindows,"with no setting saved, stacking is on");

   // ── GroupPanel: groups on the real Windows taskbar ──
   Check(GroupPanel.SafeFileName("Work: Chrome/Docs?")=="Work_ Chrome_Docs_"&&GroupPanel.SafeFileName("...")=="Group"&&GroupPanel.SafeFileName("Writing")=="Writing","a group name becomes a safe file name");
   AppGroup pinned=new AppGroup{Name="Writing \"stuff\"",IconStyle=3,IconColor=Color.FromArgb(200,40,90)};pinned.Apps.Add(new PinnedApp(@"C:\Windows\notepad.exe"));pinned.Apps.Add(site);
   string iconFile=Path.Combine(temp,"test.ico");GroupPanel.WriteIcon(pinned,iconFile);
   using(Icon readBack=new Icon(iconFile,64,64))Check(readBack.Width==64&&readBack.Height==64,"the group's icon file is a real icon Windows can read");
   string link=GroupPanel.MakeShortcut(pinned);
   Check(File.Exists(link)&&File.Exists(Path.ChangeExtension(link,".ico"))&&Path.GetDirectoryName(link).StartsWith(temp,StringComparison.OrdinalIgnoreCase),"making a taskbar icon writes a shortcut and its picture into the settings folder");
   Type shellType=Type.GetTypeFromProgID("WScript.Shell");object shell=Activator.CreateInstance(shellType);
   object made=shellType.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{link});
   string arguments=(string)made.GetType().InvokeMember("Arguments",System.Reflection.BindingFlags.GetProperty,null,made,null);
   string targetPath=(string)made.GetType().InvokeMember("TargetPath",System.Reflection.BindingFlags.GetProperty,null,made,null);
   Check(arguments=="--group \"Writing stuff\""&&String.Equals(targetPath,System.Windows.Forms.Application.ExecutablePath,StringComparison.OrdinalIgnoreCase),"the shortcut opens this program for that group, and quotes in a name cannot break out of it");
   IntPtr w1=new IntPtr(11),w2=new IntPtr(12),w3=new IntPtr(13);
   Dictionary<IntPtr,string> where=new Dictionary<IntPtr,string>{{w1,@"C:\Windows\NOTEPAD.EXE"},{w2,@"c:\other.exe"},{w3,@"C:\Windows\notepad.exe"}};
   Check(GroupPanel.WindowsOf(pinned.Apps[0],where.Keys.ToList(),where).SequenceEqual(new[]{w1,w3}),"a program in a group finds its own open windows, whatever the capital letters");
   Check(GroupPanel.WindowsOf(site,where.Keys.ToList(),where).Count==0,"a website in a group never claims a window");
  }finally{try{Directory.Delete(temp,true);}catch{}}

  Console.WriteLine(failures==0?"ALL PASSED":failures+" FAILED");return failures==0?0:1;
 }
}
}
