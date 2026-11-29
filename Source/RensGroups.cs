// 🧺 RensGroups.cs — the "make the taskbar not a clusterfuck" pieces (Ren's branch, 2026-11-29).
//
// WHO MADE WHAT. Taskbar Compass is LUKA'S. He designed it and built it with Nova (OpenAI Codex),
// and it is a seriously cool piece of work. Everything in ReplacementBar.cs and PetShop.cs is
// theirs. Luka moved on once Windows gave back the feature he wanted, but Ren still uses the
// GROUPS, so this branch (rens-groups) adds to his bar without changing how his version works.
// (Luka is named here with permission: Ren, 2026-11-29.) New code lives in THIS file wherever it
// can; ReplacementBar.cs only gets small hooks that call in here, each marked "RensGroups".
//
// WHAT THIS FILE ADDS, in Ren's words: "being able to group Chrome and group terminal and group
// programs so the entire taskbar isn't a clusterfuck", plus seeing what is already open, plus
// websites and folders inside groups.
//
//   1. STACKS      Five Chrome windows used to be five buttons. Now windows of the same program
//                  share ONE button with a little number on it. Click it for the list of windows.
//                  Can be switched off from the launcher menu ("Stack windows of the same app").
//   2. COUNTS      A group button and a pinned app show how many of their windows are open.
//   3. LINKS       A group (or a pin) can hold a website or a folder, not only a program.
//
// Nothing in here moves or animates anything by itself. It only changes what is drawn when the bar
// refreshes, the same as before.
using System;
using System.Collections.Generic;
using System.Drawing; using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CompassBar {
static class RensGroups {
 // ── 1. STACKS ───────────────────────────────────────────────────────────────────────────────
 // Which windows belong together? Windows of the same program file. If Windows will not tell us
 // the file (some protected apps), fall back to the process name, so those still stack with each
 // other. A window we can learn nothing about gets no key and keeps its own button.
 public static string Key(IntPtr window,string path){
  if(!String.IsNullOrEmpty(path))return path.ToLowerInvariant();
  try{uint pid;Native.GetWindowThreadProcessId(window,out pid);using(System.Diagnostics.Process p=System.Diagnostics.Process.GetProcessById((int)pid))return "process:"+p.ProcessName.ToLowerInvariant();}catch{return "";}
 }
 // Sort windows into stacks. Only programs with TWO OR MORE windows become a stack; a lone window
 // keeps its ordinary button. Order is kept: the first window seen decides where a stack sits, so
 // buttons do not jump around between refreshes.
 public static List<KeyValuePair<string,List<IntPtr>>> Stacks(IEnumerable<IntPtr> windows,Func<IntPtr,string> keyOf){
  List<KeyValuePair<string,List<IntPtr>>> all=new List<KeyValuePair<string,List<IntPtr>>>();
  Dictionary<string,List<IntPtr>> byKey=new Dictionary<string,List<IntPtr>>();
  foreach(IntPtr w in windows){
   string key=keyOf(w);if(String.IsNullOrEmpty(key))continue;
   List<IntPtr> list;if(!byKey.TryGetValue(key,out list)){list=new List<IntPtr>();byKey.Add(key,list);all.Add(new KeyValuePair<string,List<IntPtr>>(key,list));}
   list.Add(w);
  }
  return all.Where(s=>s.Value.Count>=2).ToList();
 }
 // The name to show for a stack: "chrome" from "c:\...\chrome.exe", "windowsterminal" from "process:windowsterminal".
 public static string StackName(string key){
  if(key.StartsWith("process:",StringComparison.Ordinal))return key.Substring(8);
  try{return Path.GetFileNameWithoutExtension(key);}catch{return key;}
 }
 // A window title short enough to fit in a menu, with "..." if it was cut.
 public static string Short(string title,int max){
  title=(title??"").Trim();if(title.Length==0)return "(untitled window)";
  return title.Length<=max?title:title.Substring(0,max-1).TrimEnd()+"…";
 }

 // ── 2. COUNTS ───────────────────────────────────────────────────────────────────────────────
 // The little number in the top corner of a button. Drawn only for 2 or more ("1" is noise).
 // 9+ for big piles, so the badge never grows wider than the button.
 public static string CountText(int count){return count<2?"":count>9?"9+":count.ToString();}
 public static void DrawCount(Graphics g,Control button,int count){
  string text=CountText(count);if(text.Length==0)return;
  float s=g.DpiX/96f;float w=(text.Length>1?19:15)*s,h=15*s;
  RectangleF box=new RectangleF(button.Width-w-2*s,2*s,w,h);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(GraphicsPath pill=new GraphicsPath()){
   float r=h;pill.AddArc(box.Left,box.Top,r,r,90,180);pill.AddArc(box.Right-r,box.Top,r,r,270,180);pill.CloseFigure();
   // Teal on near-black: 7.9:1 contrast, readable for tired eyes and in bright light.
   using(SolidBrush fill=new SolidBrush(Color.FromArgb(22,26,33)))g.FillPath(fill,pill);
   using(Pen edge=new Pen(Color.FromArgb(112,196,248),Math.Max(1,1.2f*s)))g.DrawPath(edge,pill);
  }
  using(Font f=new Font("Segoe UI Semibold",7.5f))
  using(SolidBrush ink=new SolidBrush(Color.FromArgb(238,244,251)))
  using(StringFormat centre=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
   g.DrawString(text,f,ink,box,centre);
 }
 // What a group's menu line says about an app: "Chrome" when closed, "Chrome   ● 3 open" when not.
 public static string OpenLabel(string name,int openWindows){
  return openWindows<=0?name:name+"   ●  "+openWindows+" open";
 }

 // ── 3. LINKS: websites and folders ──────────────────────────────────────────────────────────
 public static bool IsWeb(string path){
  return path!=null&&(path.StartsWith("http://",StringComparison.OrdinalIgnoreCase)||path.StartsWith("https://",StringComparison.OrdinalIgnoreCase));
 }
 public static bool IsFolder(string path){
  try{return !String.IsNullOrEmpty(path)&&!IsWeb(path)&&Directory.Exists(path);}catch{return false;}
 }
 // The name shown for anything that can sit in a group. Never throws, whatever the text is
 // (the old one-liner asked the file system to parse a web address, which it cannot always do).
 public static string NiceName(string path){
  if(String.IsNullOrEmpty(path))return "";
  if(IsWeb(path)){
   try{Uri u=new Uri(path);string host=u.Host.StartsWith("www.",StringComparison.OrdinalIgnoreCase)?u.Host.Substring(4):u.Host;
    string rest=u.AbsolutePath.Trim('/');return rest.Length==0?host:host+"/"+Short(rest,24);}catch{return path;}
  }
  try{
   string trimmed=path.TrimEnd('\\','/');
   if(IsFolder(path)){string folder=Path.GetFileName(trimmed);return folder.Length==0?trimmed:folder;}   // "D:\" has no name: show "D:"
   return Path.GetFileNameWithoutExtension(path);
  }catch{return path;}
 }
 // What someone typed, turned into a web address we can open, or null if it is not one.
 // "example.com" becomes "https://example.com". Anything that is not http(s) is refused:
 // a group must never be able to hold "file:" or "javascript:" or a program in disguise.
 public static string CleanWebAddress(string typed){
  string t=(typed??"").Trim();if(t.Length==0||t.Contains(" "))return null;
  if(!t.Contains("://"))t="https://"+t;
  Uri u;if(!Uri.TryCreate(t,UriKind.Absolute,out u))return null;
  if(u.Scheme!=Uri.UriSchemeHttp&&u.Scheme!=Uri.UriSchemeHttps)return null;
  if(!u.Host.Contains(".")&&!u.Host.Equals("localhost",StringComparison.OrdinalIgnoreCase))return null;
  return u.AbsoluteUri;
 }
 // A small globe, drawn here so a website has an icon without downloading anything from it.
 public static Bitmap WebIcon(){
  Bitmap b=new Bitmap(32,32);
  using(Graphics g=Graphics.FromImage(b)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.Transparent);
   using(SolidBrush sea=new SolidBrush(Color.FromArgb(38,120,140)))g.FillEllipse(sea,3,3,26,26);
   using(Pen line=new Pen(Color.FromArgb(214,240,246),1.6f)){
    g.DrawEllipse(line,3,3,26,26);g.DrawEllipse(line,10,3,12,26);g.DrawLine(line,3,16,29,16);g.DrawLine(line,6,9,26,9);g.DrawLine(line,6,23,26,23);
   }
  }
  return b;
 }
 // The tiny "type a website" window. Returns a cleaned address, or null if cancelled or not an address.
 public static string AskForWebsite(IWin32Window owner){
  using(Form ask=new Form{Text="Add a website to this group",ClientSize=new Size(440,150),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent,BackColor=Color.FromArgb(22,26,33),ForeColor=Color.FromArgb(238,244,251),Font=new Font("Segoe UI",10),ShowInTaskbar=false,TopMost=true}){
   ask.Controls.Add(new Label{Text="Website address (for example chaosconnector.com)",Location=new Point(18,16),Size=new Size(404,24)});
   TextBox box=new TextBox{Location=new Point(18,46),Size=new Size(404,28),AccessibleName="Website address",BackColor=Color.FromArgb(30,36,46),ForeColor=Color.FromArgb(238,244,251),BorderStyle=BorderStyle.FixedSingle};ask.Controls.Add(box);
   Button ok=new Button{Text="Add",Location=new Point(318,96),Size=new Size(104,36),DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(112,196,248),ForeColor=Color.FromArgb(15,31,44)};ok.FlatAppearance.BorderSize=0;
   Button cancel=new Button{Text="Cancel",Location=new Point(204,96),Size=new Size(104,36),DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(39,50,65),ForeColor=Color.FromArgb(238,244,251)};cancel.FlatAppearance.BorderSize=0;
   ask.Controls.Add(ok);ask.Controls.Add(cancel);ask.AcceptButton=ok;ask.CancelButton=cancel;
   while(ask.ShowDialog(owner)==DialogResult.OK){
    string address=CleanWebAddress(box.Text);if(address!=null)return address;
    MessageBox.Show(ask,"That does not look like a website address. Try something like example.com","Taskbar Compass");
   }
   return null;
  }
 }
}
}
