// 📌 GroupPanel.cs — app groups on the REAL Windows taskbar (Ren's branch, 2026-11-29).
//
// WHY THIS EXISTS. Luka's Taskbar Compass replaces the whole Windows taskbar. On Ren's PC, after a
// Windows update, the replacement floats one bar-height above the bottom of the screen (measured;
// cause not found). Ren: "I liked his other stuff but maybe you should just make the grouping work
// on their taskbar the same way?" So this is the grouping WITHOUT replacing anything.
//
// HOW IT WORKS, in plain words:
//   · A group is one icon pinned to the normal Windows taskbar.
//   · Click it and a small menu pops up right there: the apps, websites and folders in that group,
//     which of them are open, and their windows. Pick one and you are there. Then this program
//     exits. Nothing stays running in the background, and nothing is ever hidden or replaced.
//   · Run TaskbarGroups.exe by itself to make, edit and delete groups and to make their taskbar icons.
//
// WHAT IT REUSES. Luka's groups are stored exactly where his bar stores them, in the same format,
// and edited with HIS group editor. A group made here shows up in his bar and the other way round.
//
// WHAT WINDOWS DOES NOT ALLOW, so this does not pretend to: a program cannot pin itself to the
// taskbar (you right-click the icon this makes and choose "Pin to taskbar", once per group), and
// the apps inside a group still get their own taskbar button while they are open. Windows already
// stacks windows of the same app into one button by itself.
//
// Built by Source\BuildGroupPanel.ps1 into TaskbarGroups.exe (this file plus the original sources).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing; using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CompassBar {
static class GroupPanel {
 static string ShortcutFolder{get{return Path.Combine(Preferences.Folder,"Taskbar group icons");}}

 [STAThread] static int Main(string[] args){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  try{
   Preferences.Load();
   int at=Array.IndexOf(args,"--group");
   if(at>=0&&at+1<args.Length){
    string wanted=args[at+1];
    // The shortcut drops any quote marks from the name (so a name can never break out of the
    // command line), so compare with quote marks dropped here too.
    AppGroup group=Preferences.Groups.FirstOrDefault(g=>String.Equals(g.Name.Replace("\"",""),wanted.Replace("\"",""),StringComparison.OrdinalIgnoreCase));
    if(group==null){MessageBox.Show("There is no group called \""+wanted+"\" any more.\n\nOpen Taskbar Groups to make it again, or unpin this icon.","Taskbar Groups");return 1;}
    Application.Run(new PanelHost(group));return 0;
   }
   // "--make-icons": make (or refresh) the taskbar icon for every group, show nothing, and exit.
   // Prints nothing; the icons land in the settings folder under "Taskbar group icons".
   if(args.Contains("--make-icons")){foreach(AppGroup g in Preferences.Groups)MakeShortcut(g);return 0;}
   Application.Run(new GroupManager());return 0;
  }catch(Exception ex){MessageBox.Show("Taskbar Groups hit a problem and stopped.\n\n"+ex.Message,"Taskbar Groups");return 2;}
 }

 // ── what the menu needs to know: which windows belong to which member of the group ──
 public static List<IntPtr> WindowsOf(PinnedApp app,List<IntPtr> windows,Dictionary<IntPtr,string> paths){
  if(String.IsNullOrEmpty(app.Target))return new List<IntPtr>();      // websites and folders own no windows
  return windows.Where(h=>String.Equals(paths[h],app.Target,StringComparison.OrdinalIgnoreCase)).ToList();
 }
 public static void Launch(string file){
  try{ProcessStartInfo start=file.StartsWith("shell:AppsFolder\\",StringComparison.OrdinalIgnoreCase)?new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\""+file.Replace("\"","")+"\""):new ProcessStartInfo(file);start.UseShellExecute=true;Process.Start(start);}
  catch(Exception ex){MessageBox.Show("Could not open "+file+"\n"+ex.Message,"Taskbar Groups");}
 }

 // ── the taskbar icon for a group: a shortcut to this program with the group's name and picture ──
 // The icon file is a PNG inside an .ico wrapper (Windows has read those since Vista), so the
 // picture stays crisp instead of being squashed to 16 colours.
 public static void WriteIcon(AppGroup group,string file){
  using(Bitmap canvas=new Bitmap(64,64))using(Graphics g=Graphics.FromImage(canvas)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.Clear(Color.Transparent);
   using(Bitmap picture=group.IconStyle!=0?GroupIcon.Create(group.IconStyle,group.IconColor):group.IconApp!=null?group.IconApp.GetIcon():GroupIcon.Create(1,group.IconColor))g.DrawImage(picture,new Rectangle(0,0,64,64));
   using(MemoryStream png=new MemoryStream()){
    canvas.Save(png,System.Drawing.Imaging.ImageFormat.Png);byte[] data=png.ToArray();
    using(FileStream f=File.Create(file))using(BinaryWriter w=new BinaryWriter(f)){
     w.Write((short)0);w.Write((short)1);w.Write((short)1);                       // icon file, one picture
     w.Write((byte)64);w.Write((byte)64);w.Write((byte)0);w.Write((byte)0);w.Write((short)1);w.Write((short)32);
     w.Write(data.Length);w.Write(22);w.Write(data);
    }
   }
  }
 }
 public static string SafeFileName(string name){
  string cleaned=new string(name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray()).Trim().TrimEnd('.');
  return cleaned.Length==0?"Group":cleaned;
 }
 // Makes (or refreshes) the shortcut and returns where it is.
 public static string MakeShortcut(AppGroup group){
  Directory.CreateDirectory(ShortcutFolder);
  string baseName=SafeFileName(group.Name),icon=Path.Combine(ShortcutFolder,baseName+".ico"),link=Path.Combine(ShortcutFolder,baseName+".lnk");
  WriteIcon(group,icon);
  object shell=null,shortcut=null;
  try{
   Type t=Type.GetTypeFromProgID("WScript.Shell");shell=Activator.CreateInstance(t);
   shortcut=t.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{link});
   Type s=shortcut.GetType();Action<string,object> set=delegate(string property,object value){s.InvokeMember(property,System.Reflection.BindingFlags.SetProperty,null,shortcut,new object[]{value});};
   set("TargetPath",Application.ExecutablePath);set("Arguments","--group \""+group.Name.Replace("\"","")+"\"");
   set("WorkingDirectory",Path.GetDirectoryName(Application.ExecutablePath));set("IconLocation",icon+",0");set("Description","Open the "+group.Name+" group");
   s.InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,shortcut,null);
  }finally{if(shortcut!=null)Marshal.ReleaseComObject(shortcut);if(shell!=null)Marshal.ReleaseComObject(shell);}
  return link;
 }
}

// The invisible window that owns the pop-up menu. It appears nowhere and exits when the menu closes.
sealed class PanelHost:Form {
 readonly AppGroup group;ContextMenuStrip menu;bool editing;
 public PanelHost(AppGroup group){this.group=group;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Location=new Point(-32000,-32000);Size=new Size(1,1);Opacity=0;Text="Taskbar Groups";}
 protected override void OnShown(EventArgs e){base.OnShown(e);BeginInvoke((Action)ShowPanel);}
 void ShowPanel(){
  menu=new DarkMenu();menu.ImageScalingSize=new Size(24,24);
  List<IntPtr> windows=Native.Windows(Process.GetCurrentProcess().Id);Dictionary<IntPtr,string> paths=windows.ToDictionary(h=>h,h=>PinnedApp.WindowPath(h));
  int open=group.Apps.Sum(a=>GroupPanel.WindowsOf(a,windows,paths).Count);
  menu.Items.Add(new ToolStripMenuItem(group.Name+"  ·  "+group.Apps.Count+" items"+(open>0?", "+open+" open":"")){Enabled=false});menu.Items.Add(new ToolStripSeparator());
  foreach(PinnedApp app in group.Apps){
   PinnedApp target=app;Bitmap icon=app.GetIcon();menu.Disposed+=delegate{icon.Dispose();};
   List<IntPtr> mine=GroupPanel.WindowsOf(app,windows,paths);
   ToolStripMenuItem item=new ToolStripMenuItem(RensGroups.OpenLabel(app.Name,mine.Count),icon);menu.Items.Add(item);
   if(mine.Count==0)item.Click+=delegate{Remember(target);GroupPanel.Launch(target.Path);};
   else if(mine.Count==1){IntPtr only=mine[0];item.Click+=delegate{Remember(target);Native.Activate(only);};}
   else{
    foreach(IntPtr h in mine){IntPtr window=h;item.DropDownItems.Add(RensGroups.Short(Native.Title(h),70),null,delegate{Remember(target);Native.Activate(window);});}
    item.DropDownItems.Add(new ToolStripSeparator());item.DropDownItems.Add("Open a new window",null,delegate{Remember(target);GroupPanel.Launch(target.Path);});
   }
  }
  if(group.Apps.Count==0)menu.Items.Add(new ToolStripMenuItem("Nothing in this group yet"){Enabled=false});
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Edit this group...",null,delegate{editing=true;BeginInvoke((Action)EditThenExit);});
  menu.Items.Add("All my groups...",null,delegate{try{Process.Start(Application.ExecutablePath);}catch{}});
  menu.Closed+=delegate{if(!editing)BeginInvoke((Action)Close);};
  // Pop up at the mouse, on the side that has room: above when the taskbar is at the bottom, and so on.
  Point at=Cursor.Position;Rectangle work=Screen.FromPoint(at).WorkingArea;DarkMenu.Style(menu);Size size=menu.GetPreferredSize(Size.Empty);
  int x=Math.Max(work.Left,Math.Min(at.X-size.Width/2,work.Right-size.Width));
  int y=at.Y>=work.Bottom?work.Bottom-size.Height-4:at.Y<=work.Top?work.Top+4:Math.Max(work.Top,Math.Min(at.Y-size.Height,work.Bottom-size.Height));
  if(at.X<=work.Left)x=work.Left+4;if(at.X>=work.Right)x=work.Right-size.Width-4;
  Native.SetForegroundWindow(Handle);        // so a click anywhere else closes the menu
  menu.Show(new Point(x,y));
 }
 // Remembering the last app used is what gives an "app icon" style group its picture, as in Luka's bar.
 void Remember(PinnedApp app){try{group.LastSelected=app.Path;Preferences.SaveGroups();}catch{}}
 void EditThenExit(){
  try{GroupManager.Edit(group,this);}finally{Close();}
 }
}

// The small window for making, editing and deleting groups, and making their taskbar icons.
sealed class GroupManager:Form {
 readonly ListBox list=new ListBox();readonly Label help=new Label();
 public GroupManager(){
  Text="Taskbar Groups";Icon=AppIdentity.Icon;ClientSize=new Size(560,430);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  BackColor=Color.FromArgb(22,26,33);ForeColor=Color.FromArgb(238,244,251);Font=new Font("Segoe UI",10);
  Controls.Add(new Label{Text="Your groups",Location=new Point(24,18),Size=new Size(512,36),Font=new Font("Segoe UI Semibold",17)});
  list.SetBounds(24,62,330,290);list.BackColor=Color.FromArgb(30,36,46);list.ForeColor=ForeColor;list.BorderStyle=BorderStyle.None;list.IntegralHeight=false;list.Font=new Font("Segoe UI",11);list.AccessibleName="Your groups";Controls.Add(list);
  string[] names={"New group...","Edit...","Make taskbar icon","Delete"};Action[] actions={New,EditSelected,MakeIcon,Delete};
  for(int i=0;i<names.Length;i++){Action run=actions[i];Button b=new Button{Text=names[i],Location=new Point(372,62+i*50),Size=new Size(164,40),FlatStyle=FlatStyle.Flat,BackColor=i==2?Color.FromArgb(112,196,248):Color.FromArgb(39,50,65),ForeColor=i==2?Color.FromArgb(15,31,44):ForeColor,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;b.Click+=delegate{run();};Controls.Add(b);}
  help.SetBounds(24,362,512,60);help.ForeColor=Color.FromArgb(180,192,207);help.Text="Pick a group and choose Make taskbar icon. A folder opens with the icon in it: right-click it, choose Show more options, then Pin to taskbar. Do that once per group.";Controls.Add(help);
  list.DoubleClick+=delegate{EditSelected();};Fill(null);
 }
 void Fill(string select){
  list.Items.Clear();foreach(AppGroup g in Preferences.Groups)list.Items.Add(g.Name+"   ("+g.Apps.Count+")");
  int index=select==null?-1:Preferences.Groups.FindIndex(g=>g.Name==select);if(index<0&&list.Items.Count>0)index=0;if(index>=0)list.SelectedIndex=index;
 }
 AppGroup Selected{get{return list.SelectedIndex<0||list.SelectedIndex>=Preferences.Groups.Count?null:Preferences.Groups[list.SelectedIndex];}}
 // Runs Luka's group editor and saves what it returns. Shared with the pop-up menu's "Edit this group".
 public static string Edit(AppGroup group,IWin32Window owner){
  using(GroupEditor editor=new GroupEditor(group){TopMost=true}){
   if(editor.ShowDialog(owner)!=DialogResult.OK)return group==null?null:group.Name;
   if(editor.UngroupRequested){foreach(PinnedApp app in group.Apps)Preferences.Add(app.Path);Preferences.Groups.Remove(group);Preferences.SaveGroups();Preferences.SavePins();return null;}
   if(group!=null){editor.Result.LastSelected=group.LastSelected;Preferences.Groups[Preferences.Groups.IndexOf(group)]=editor.Result;}else Preferences.Groups.Add(editor.Result);
   Preferences.SaveGroups();
   // If this group already has a taskbar icon, redraw it so a new colour or shape shows up.
   try{string old=group==null?null:Path.Combine(Preferences.Folder,"Taskbar group icons",GroupPanel.SafeFileName(group.Name)+".lnk");if(old!=null&&File.Exists(old)&&editor.Result.Name==group.Name)GroupPanel.MakeShortcut(editor.Result);}catch{}
   return editor.Result.Name;
  }
 }
 void New(){Fill(Edit(null,this));}
 void EditSelected(){AppGroup g=Selected;if(g==null){New();return;}Fill(Edit(g,this));}
 void MakeIcon(){
  AppGroup g=Selected;if(g==null){MessageBox.Show(this,"Make a group first.","Taskbar Groups");return;}
  try{string link=GroupPanel.MakeShortcut(g);Process.Start("explorer.exe","/select,\""+link+"\"");}
  catch(Exception ex){MessageBox.Show(this,"The taskbar icon could not be made.\n\n"+ex.Message,"Taskbar Groups");}
 }
 void Delete(){
  AppGroup g=Selected;if(g==null)return;
  if(MessageBox.Show(this,"Delete the group \""+g.Name+"\"?\n\nThe apps themselves are not touched. If its icon is pinned to the taskbar, unpin that yourself.","Taskbar Groups",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  Preferences.Groups.Remove(g);Preferences.SaveGroups();
  foreach(string ext in new[]{".lnk",".ico"})try{File.Delete(Path.Combine(Preferences.Folder,"Taskbar group icons",GroupPanel.SafeFileName(g.Name)+ext));}catch{}
  Fill(null);
 }
}
}
