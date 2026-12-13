using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing; using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
[assembly: System.Reflection.AssemblyTitle("Taskbar Compass")]
[assembly: System.Reflection.AssemblyDescription("A configurable Windows replacement taskbar")]
[assembly: System.Reflection.AssemblyProduct("Taskbar Compass")]
[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("Ace + Daydice + Companions 1.4.0")]
namespace CompassBar {
static class AppIdentity {
 public static readonly Icon Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
}
static class PopupTheme {
 public static readonly Color Background=Color.FromArgb(22,26,33), Surface=Color.FromArgb(34,41,52), Ink=Color.FromArgb(238,244,251), Accent=Color.FromArgb(112,196,248);
 public static void Style(Form form){form.BackColor=Background;form.ForeColor=Ink;form.Font=new Font("Segoe UI",10);form.AutoScaleMode=AutoScaleMode.Dpi;StyleControls(form);}
 static void StyleControls(Control parent){foreach(Control control in parent.Controls){Button button=control as Button;if(button!=null){button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderSize=0;button.BackColor=Surface;button.ForeColor=Ink;button.Cursor=Cursors.Hand;}TextBox text=control as TextBox;if(text!=null){text.BackColor=Surface;text.ForeColor=Ink;text.BorderStyle=BorderStyle.FixedSingle;}StyleControls(control);}}
 public static Button Button(string label,DialogResult result,bool primary){Button b=new Button{Text=label,AutoSize=true,MinimumSize=new Size(104,38),DialogResult=result,FlatStyle=FlatStyle.Flat,BackColor=primary?Accent:Surface,ForeColor=primary?Color.FromArgb(15,31,44):Ink,Margin=new Padding(8,0,0,0),Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;return b;}
}
static class PopupMessage {
 public static DialogResult Show(string text,string title){return Show(null,text,title);}
 public static DialogResult Show(IWin32Window owner,string text){return Show(owner,text,"Taskbar Compass");}
 public static DialogResult Show(IWin32Window owner,string text,string title){return Show(owner,text,title,MessageBoxButtons.OK,MessageBoxIcon.None,MessageBoxDefaultButton.Button1);}
 public static DialogResult Show(IWin32Window owner,string text,string title,MessageBoxButtons buttons,MessageBoxIcon icon){return Show(owner,text,title,buttons,icon,MessageBoxDefaultButton.Button1);}
 public static DialogResult Show(IWin32Window owner,string text,string title,MessageBoxButtons buttons,MessageBoxIcon icon,MessageBoxDefaultButton defaultButton){
  using(Form dialog=Create(text,title,buttons,defaultButton)){return owner==null?dialog.ShowDialog():dialog.ShowDialog(owner);}
 }
 internal static Form Create(string text,string title,MessageBoxButtons buttons,MessageBoxDefaultButton defaultButton){
  Form dialog=new Form{Text=title,Icon=AppIdentity.Icon,ClientSize=new Size(560,360),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false};PopupTheme.Style(dialog);
  Label heading=new Label{Text=title,Location=new Point(26,22),Size=new Size(508,40),Font=new Font("Segoe UI Semibold",18),ForeColor=PopupTheme.Accent};dialog.Controls.Add(heading);
  Panel body=new Panel{Location=new Point(26,78),Size=new Size(508,204),AutoScroll=true};dialog.Controls.Add(body);
  Label message=new Label{Text=text,AutoSize=true,MaximumSize=new Size(480,0),ForeColor=PopupTheme.Ink};body.Controls.Add(message);
  FlowLayoutPanel actions=new FlowLayoutPanel{FlowDirection=FlowDirection.RightToLeft,Location=new Point(26,304),Size=new Size(508,42)};dialog.Controls.Add(actions);
  if(buttons==MessageBoxButtons.YesNo){Button no=PopupTheme.Button("Cancel",DialogResult.No,false),yes=PopupTheme.Button("Yes, continue",DialogResult.Yes,true);actions.Controls.Add(no);actions.Controls.Add(yes);dialog.CancelButton=no;dialog.AcceptButton=defaultButton==MessageBoxDefaultButton.Button2?no:yes;dialog.Shown+=delegate{if(defaultButton==MessageBoxDefaultButton.Button2)no.Focus();else yes.Focus();};}
  else{Button okay=PopupTheme.Button("Got it",DialogResult.OK,true);actions.Controls.Add(okay);dialog.AcceptButton=okay;dialog.CancelButton=okay;}
  return dialog;
 }
}
sealed class ThemeColorPicker:Form {
 public Color Color{get;set;} public bool FullOpen{get;set;}public bool AnyColor{get;set;}
 readonly Panel preview=new Panel();readonly TextBox hex=new TextBox();readonly Label error=new Label();readonly TrackBar[] channels=new TrackBar[3];bool syncing;
 public ThemeColorPicker(){Text="Choose a colour";Icon=AppIdentity.Icon;ClientSize=new Size(500,420);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;PopupTheme.Style(this);
  Controls.Add(new Label{Text="Make it your colour",Location=new Point(24,20),Size=new Size(450,36),Font=new Font("Segoe UI Semibold",18),ForeColor=PopupTheme.Accent});
  preview.SetBounds(24,76,452,66);Controls.Add(preview);
  string[] names={"Red","Green","Blue"};for(int i=0;i<3;i++){Controls.Add(new Label{Text=names[i],Location=new Point(24,163+i*45),Size=new Size(70,28)});TrackBar slider=new TrackBar{Minimum=0,Maximum=255,TickStyle=TickStyle.None,Location=new Point(100,155+i*45),Size=new Size(376,40),BackColor=PopupTheme.Background,AccessibleName=names[i]};channels[i]=slider;slider.ValueChanged+=delegate{if(!syncing)UpdateColor(System.Drawing.Color.FromArgb(channels[0].Value,channels[1].Value,channels[2].Value));};Controls.Add(slider);}
  Controls.Add(new Label{Text="Hex colour",Location=new Point(24,300),Size=new Size(95,28)});hex.SetBounds(126,297,180,30);hex.AccessibleName="Hex colour";Controls.Add(hex);error.SetBounds(24,330,452,25);error.ForeColor=System.Drawing.Color.Salmon;Controls.Add(error);
  Button cancel=PopupTheme.Button("Cancel",DialogResult.Cancel,false);cancel.Location=new Point(250,365);Controls.Add(cancel);CancelButton=cancel;
  Button apply=PopupTheme.Button("Use colour",DialogResult.None,true);apply.Location=new Point(366,365);Controls.Add(apply);AcceptButton=apply;
  apply.Click+=delegate{Color parsed;if(!TryParse(hex.Text,out parsed)){error.Text="Enter six hex digits, for example #70C4F8.";hex.Focus();return;}Color=parsed;DialogResult=DialogResult.OK;Close();};
  PopupTheme.Style(this);apply.BackColor=PopupTheme.Accent;apply.ForeColor=PopupTheme.Background;Shown+=delegate{UpdateColor(Color);};
 }
 internal static bool TryParse(string value,out Color color){int rgb;color=System.Drawing.Color.Empty;string digits=(value??"").Trim().TrimStart('#');if(digits.Length!=6||!int.TryParse(digits,System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out rgb))return false;color=System.Drawing.Color.FromArgb((rgb>>16)&255,(rgb>>8)&255,rgb&255);return true;}
 void UpdateColor(Color color){syncing=true;Color=color;preview.BackColor=color;hex.Text="#"+color.R.ToString("X2")+color.G.ToString("X2")+color.B.ToString("X2");channels[0].Value=color.R;channels[1].Value=color.G;channels[2].Value=color.B;error.Text="";syncing=false;}
}

enum Edge { Left=0, Top=1, Right=2, Bottom=3 }
static class DiagnosticLog {
 public static void Write(string message){try{Directory.CreateDirectory(RecoveryRecord.Folder);string file=Path.Combine(RecoveryRecord.Folder,"diagnostics-"+Process.GetCurrentProcess().Id+".log");if(File.Exists(file)&&new FileInfo(file).Length>131072)File.WriteAllText(file,"");File.AppendAllText(file,DateTime.UtcNow.ToString("o")+" "+message+Environment.NewLine);}catch{}}
}
sealed class CompactTip:ToolTip {
 readonly Font font=new Font("Segoe UI",9);
 public static string Clean(string text){string clean=System.Text.RegularExpressions.Regex.Replace(text??"","\\s+"," ").Trim();return clean.Length>180?clean.Substring(0,177)+"...":clean;}
 public new void SetToolTip(Control control,string text){base.SetToolTip(control,Clean(text));}
 public CompactTip(){OwnerDraw=true;InitialDelay=500;ReshowDelay=150;AutoPopDelay=5000;UseAnimation=false;UseFading=false;
  Popup+=delegate(object sender,PopupEventArgs e){float scale;using(Graphics g=e.AssociatedControl.CreateGraphics())scale=g.DpiX/96f;Size text=TextRenderer.MeasureText(GetToolTip(e.AssociatedControl),font,new Size((int)(300*scale),Int32.MaxValue),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);e.ToolTipSize=new Size(text.Width+12,text.Height+10);};
  Draw+=delegate(object sender,DrawToolTipEventArgs e){using(SolidBrush fill=new SolidBrush(Color.FromArgb(22,26,33)))e.Graphics.FillRectangle(fill,e.Bounds);using(Pen border=new Pen(Color.FromArgb(57,68,83)))e.Graphics.DrawRectangle(border,0,0,e.Bounds.Width-1,e.Bounds.Height-1);TextRenderer.DrawText(e.Graphics,e.ToolTipText,font,new Rectangle(6,5,e.Bounds.Width-12,e.Bounds.Height-10),Color.FromArgb(238,244,251),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);};
 }
 protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing)font.Dispose();}
}
sealed class MenuColors:ProfessionalColorTable {
 public override Color ToolStripDropDownBackground{get{return Color.FromArgb(22,26,33);}}
 public override Color ImageMarginGradientBegin{get{return ToolStripDropDownBackground;}}
 public override Color ImageMarginGradientMiddle{get{return ToolStripDropDownBackground;}}
 public override Color ImageMarginGradientEnd{get{return ToolStripDropDownBackground;}}
 public override Color MenuBorder{get{return Color.FromArgb(57,68,83);}}
}
sealed class DarkMenuRenderer:ToolStripProfessionalRenderer {
 public DarkMenuRenderer():base(new MenuColors()){RoundedEdges=false;}
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  Rectangle r=new Rectangle(2,1,e.Item.Width-4,e.Item.Height-2);bool selected=e.Item.Enabled&&(e.Item.Selected||e.Item.Pressed);
  using(SolidBrush fill=new SolidBrush(selected?Color.FromArgb(39,62,82):Color.FromArgb(22,26,33)))e.Graphics.FillRectangle(fill,r);
  if(selected)using(SolidBrush accent=new SolidBrush(Color.FromArgb(112,196,248)))e.Graphics.FillRectangle(accent,r.Left,r.Top,3,r.Height);
 }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
  Color ink=e.Item.Enabled?Color.FromArgb(238,244,251):Color.FromArgb(152,165,183);
  TextRenderer.DrawText(e.Graphics,CompactTip.Clean(e.Text),e.TextFont,e.TextRectangle,ink,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 }
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=Color.FromArgb(152,190,218);base.OnRenderArrow(e);}
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){using(Pen line=new Pen(Color.FromArgb(47,57,70)))e.Graphics.DrawLine(line,14,e.Item.Height/2,e.Item.Width-14,e.Item.Height/2);}
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){Rectangle r=e.ImageRectangle;using(Pen pen=new Pen(Color.FromArgb(112,196,248),2)){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;e.Graphics.DrawLines(pen,new[]{new Point(r.Left+2,r.Top+r.Height/2),new Point(r.Left+r.Width/2-1,r.Bottom-4),new Point(r.Right-1,r.Top+3)});}}
}
sealed class DarkMenu:ContextMenuStrip {
 static readonly ToolStripRenderer Theme=new DarkMenuRenderer();
 public DarkMenu(){Renderer=Theme;BackColor=Color.FromArgb(22,26,33);ForeColor=Color.FromArgb(238,244,251);Font=new Font("Segoe UI",10);Padding=new Padding(3);ShowImageMargin=true;}
 protected override void OnOpening(System.ComponentModel.CancelEventArgs e){typed="";banner=null;Style(this);base.OnOpening(e);}

 // ⌨️ TYPE-TO-SEARCH (Ren, 2026-12-03: typing "chrome" in the Apps menu fired the "Restart..."
 //    mnemonic, because a plain letter key in a Windows menu JUMPS to the first item starting with
 //    that letter and can activate it. On a menu that contains "Restart" and "Shut down", a stray
 //    keystroke is a rebooted PC.
 //    So: we swallow every plain letter/number keystroke before Windows can treat it as a mnemonic,
 //    and use it to FILTER the menu instead. Backspace deletes a character, Escape clears the
 //    filter (and only closes the menu once there is nothing left to clear).
 //    A keystroke that would match nothing is ignored, so you can never type yourself into an
 //    empty menu and wonder where everything went.
 string typed="";
 ToolStripMenuItem banner;            // the little "Showing: chr" line we add at the top
 static string Plain(string s){return (s??"").Replace("&","");}

 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
  if((keyData&Keys.Modifiers)==Keys.None){
   Keys key=keyData&Keys.KeyCode;
   char c='\0';
   if(key>=Keys.A&&key<=Keys.Z)c=(char)('a'+(key-Keys.A));
   else if(key>=Keys.D0&&key<=Keys.D9)c=(char)('0'+(key-Keys.D0));
   else if(key>=Keys.NumPad0&&key<=Keys.NumPad9)c=(char)('0'+(key-Keys.NumPad0));
   else if(key==Keys.Space&&typed.Length>0)c=' ';   // space only once we are already filtering,
                                                    // so it still activates a highlighted item otherwise
   if(c!='\0'){if(Filter(typed+c))return true;return true;}   // swallow either way: never a mnemonic
   if(key==Keys.Back&&typed.Length>0){Filter(typed.Substring(0,typed.Length-1));return true;}
   if(key==Keys.Escape&&typed.Length>0){Filter("");return true;}
  }
  return base.ProcessCmdKey(ref msg,keyData);
 }

 // Returns false when the candidate matches nothing (so the caller can leave the filter alone).
 bool Filter(string candidate){
  List<ToolStripItem> real=new List<ToolStripItem>();
  foreach(ToolStripItem i in Items)if(i!=banner)real.Add(i);
  if(candidate.Length>0){
   bool any=false;
   foreach(ToolStripItem i in real)
    if(!(i is ToolStripSeparator)&&i.Enabled&&Plain(i.Text).ToLowerInvariant().Contains(candidate))any=true;
   if(!any)return false;                       // dead end: ignore the keystroke entirely
  }
  typed=candidate;
  foreach(ToolStripItem i in real){
   if(typed.Length==0){i.Visible=true;continue;}
   if(i is ToolStripSeparator){i.Visible=false;continue;}        // separators mean nothing while filtering
   i.Visible=i.Enabled&&Plain(i.Text).ToLowerInvariant().Contains(typed);
  }
  if(typed.Length==0){if(banner!=null){Items.Remove(banner);banner.Dispose();banner=null;}}
  else{
   if(banner==null){banner=new ToolStripMenuItem(""){Enabled=false};Items.Insert(0,banner);}
   banner.Text="Showing: "+typed+"   (Esc clears)";banner.Visible=true;
  }
  Style(this);
  return true;
 }
 static void AttachSubmenu(object sender,EventArgs e){
  ToolStripMenuItem item=(ToolStripMenuItem)sender;ToolStripDropDown child=item.DropDown;ToolStrip parent=item.Owner;
  if(parent==null||!child.Visible)return;
  Native.RECT outer,inner;if(!Native.GetWindowRect(parent.Handle,out outer)||!Native.GetWindowRect(child.Handle,out inner))return;
  Rectangle work=Screen.FromHandle(parent.Handle).WorkingArea;int width=inner.R-inner.L;
  const int gap=4;int x=outer.R+gap;if(x+width>work.Right&&outer.L-width-gap>=work.Left)x=outer.L-width-gap;
  x=Math.Max(work.Left,Math.Min(x,work.Right-width));
  Native.SetWindowPos(child.Handle,IntPtr.Zero,x,inner.T,0,0,0x15);
 }
 public static void Style(ToolStrip strip){
  strip.Renderer=Theme;strip.BackColor=Color.FromArgb(22,26,33);strip.ForeColor=Color.FromArgb(238,244,251);strip.Padding=new Padding(3);
  float scale;using(Graphics g=strip.CreateGraphics())scale=g.DpiX/96f;
  int widest=strip.Items.Cast<ToolStripItem>().Where(i=>!(i is ToolStripSeparator)).Select(i=>TextRenderer.MeasureText(CompactTip.Clean(i.Text),strip.Font).Width).DefaultIfEmpty(0).Max();
  int width=Math.Max((int)(180*scale),Math.Min((int)(300*scale),widest+(int)(54*scale)));
  foreach(ToolStripItem item in strip.Items){item.ForeColor=strip.ForeColor;item.AutoSize=false;item.Size=new Size(width,(int)((item is ToolStripSeparator?8:item.Enabled?28:24)*scale));
   ToolStripMenuItem menu=item as ToolStripMenuItem;if(menu!=null&&menu.HasDropDownItems){menu.DropDown.Font=strip.Font;Style(menu.DropDown);menu.DropDownOpened-=AttachSubmenu;menu.DropDownOpened+=AttachSubmenu;}
  }
 }
}
sealed class SearchEntry {
 public string Name,File;public IntPtr Window;
 public string Label{get{return Name+(Window==IntPtr.Zero?"":" (open)");}}
}
sealed class QuickSite {
 public string Name,Url;
 public override string ToString(){return Name;}
}
static class QuickSites {
 public static bool NormalizeUrl(string text,out string url){
  url=null;string input=text.Trim();if(input.IndexOf(":",StringComparison.Ordinal)<0)input="https://"+input;
  Uri uri;if(!Uri.TryCreate(input,UriKind.Absolute,out uri)||(uri.Scheme!=Uri.UriSchemeHttps&&uri.Scheme!=Uri.UriSchemeHttp)||String.IsNullOrEmpty(uri.Host))return false;
  url=uri.AbsoluteUri;return true;
 }
 public static List<QuickSite> Load(){
  string file=Path.Combine(Preferences.Folder,"quick-sites.txt");
  if(!File.Exists(file))return new List<QuickSite>{new QuickSite{Name="YouTube",Url="https://www.youtube.com/"},new QuickSite{Name="Amazon",Url="https://www.amazon.com/"}};
  List<QuickSite> sites=new List<QuickSite>();
  foreach(string line in File.ReadAllLines(file))try{string[] fields=line.Split('|');if(fields.Length!=2)continue;string name=Encoding.UTF8.GetString(Convert.FromBase64String(fields[0])).Trim(),url;if(name.Length>0&&NormalizeUrl(Encoding.UTF8.GetString(Convert.FromBase64String(fields[1])),out url))sites.Add(new QuickSite{Name=name,Url=url});}catch(FormatException){}
  return sites;
 }
 public static void Save(IEnumerable<QuickSite> sites){
  string[] lines=sites.Select(s=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s.Name))+"|"+Convert.ToBase64String(Encoding.UTF8.GetBytes(s.Url))).ToArray();
  Directory.CreateDirectory(Preferences.Folder);string file=Path.Combine(Preferences.Folder,"quick-sites.txt"),temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{File.WriteAllLines(temp,lines);if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static void AddTo(ToolStripItemCollection items,Action<string> launch){
  foreach(QuickSite site in Load()){string url=site.Url;items.Add("Open "+site.Name.Replace("&","&&"),null,delegate{launch(url);});}
 }
}
sealed class QuickSitesEditor:Form {
 readonly ListBox sites=new ListBox();readonly TextBox name=new TextBox(),url=new TextBox();
 public QuickSitesEditor(){
  Text="Edit quick websites";Icon=AppIdentity.Icon;ClientSize=new Size(520,490);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(22,26,33);ForeColor=Color.FromArgb(238,244,251);
  Controls.Add(new Label{Text="Your quick websites",Location=new Point(24,18),Size=new Size(470,32),Font=new Font("Segoe UI Semibold",13)});
  sites.SetBounds(24,62,472,170);sites.BackColor=Color.FromArgb(34,41,52);sites.ForeColor=ForeColor;sites.BorderStyle=BorderStyle.FixedSingle;Controls.Add(sites);
  foreach(QuickSite site in QuickSites.Load())sites.Items.Add(site);
  Controls.Add(new Label{Text="Button name",Location=new Point(24,248),Size=new Size(130,24)});name.SetBounds(158,245,338,28);name.MaxLength=60;Controls.Add(name);
  Controls.Add(new Label{Text="Website address",Location=new Point(24,287),Size=new Size(130,24)});url.SetBounds(158,284,338,28);Controls.Add(url);
  Controls.Add(new Label{Text="Example: youtube.com — then click Add / update.",Location=new Point(24,324),Size=new Size(472,24),ForeColor=Color.FromArgb(152,165,183)});
  sites.SelectedIndexChanged+=delegate{QuickSite site=sites.SelectedItem as QuickSite;if(site!=null){name.Text=site.Name;url.Text=site.Url;}};
  AddButton("New",24,362,88,delegate{sites.ClearSelected();name.Clear();url.Clear();name.Focus();});
  AddButton("Add / update",124,362,160,delegate{string address,title=name.Text.Trim();if(title.Length==0){PopupMessage.Show(this,"Enter a button name.");name.Focus();return;}if(!QuickSites.NormalizeUrl(url.Text,out address)){PopupMessage.Show(this,"Enter a website address, such as youtube.com or https://example.com.");url.Focus();return;}int index=sites.SelectedIndex;QuickSite site=new QuickSite{Name=title,Url=address};if(index>=0)sites.Items[index]=site;else index=sites.Items.Add(site);sites.SelectedIndex=index;});
  AddButton("Remove",296,362,100,delegate{int index=sites.SelectedIndex;if(index>=0){sites.Items.RemoveAt(index);sites.ClearSelected();name.Clear();url.Clear();}});
  AddButton("Save",276,434,104,delegate{try{QuickSites.Save(sites.Items.Cast<QuickSite>());DialogResult=DialogResult.OK;Close();}catch(Exception ex){PopupMessage.Show(this,"Couldn't save your websites.\n"+ex.Message,"Taskbar Compass");}});
  Button cancel=AddButton("Cancel",392,434,104,delegate{DialogResult=DialogResult.Cancel;Close();});CancelButton=cancel;PopupTheme.Style(this);
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
 }
 Button AddButton(string text,int x,int y,int width,Action action){Button button=new Button{Text=text,Location=new Point(x,y),Size=new Size(width,36),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(39,62,82),ForeColor=ForeColor};button.FlatAppearance.BorderSize=0;button.Click+=delegate{action();};Controls.Add(button);return button;}
}
sealed class SearchWindow:Form {
 readonly TextBox query=new TextBox();readonly ListBox results=new ListBox();readonly Label status=new Label(),empty=new Label();readonly Button open=new Button();readonly List<SearchEntry> catalog;
 readonly Dictionary<SearchEntry,Bitmap> icons=new Dictionary<SearchEntry,Bitmap>();
 readonly Color muted=Color.FromArgb(152,165,183),ink=Color.FromArgb(238,244,251);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
 public SearchEntry Selected;
 public SearchWindow(){
  SuspendLayout();Text="Taskbar Compass - Search";Icon=AppIdentity.Icon;ClientSize=new Size(640,580);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(22,26,33);ForeColor=ink;
  Controls.Add(new Label{Text="Find your next app",Location=new Point(26,21),Size=new Size(580,42),Font=new Font("Segoe UI Semibold",23)});
  Controls.Add(new Label{Text="Your apps and open windows, one search away.",Location=new Point(28,68),Size=new Size(580,24),ForeColor=muted});
  Panel field=new Panel{Location=new Point(28,108),Size=new Size(584,54),BackColor=Color.FromArgb(34,41,52)};Controls.Add(field);
  field.Paint+=delegate(object sender,PaintEventArgs e){float scale=field.Width/584f;using(Pen pen=new Pen(Color.FromArgb(112,196,248),2*scale)){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;e.Graphics.DrawEllipse(pen,17*scale,17*scale,14*scale,14*scale);e.Graphics.DrawLine(pen,29*scale,29*scale,36*scale,36*scale);}using(Pen border=new Pen(Color.FromArgb(66,90,113)))e.Graphics.DrawRectangle(border,0,0,field.Width-1,field.Height-1);};
  query.BorderStyle=BorderStyle.None;query.BackColor=field.BackColor;query.ForeColor=ink;query.Font=new Font("Segoe UI",13);query.SetBounds(50,14,518,28);query.AccessibleName="Search apps and open windows";field.Controls.Add(query);
  status.SetBounds(28,179,584,24);status.ForeColor=muted;status.Font=new Font("Segoe UI Semibold",9);Controls.Add(status);
  results.SetBounds(28,211,584,280);results.DisplayMember="Label";results.BorderStyle=BorderStyle.None;results.BackColor=BackColor;results.ForeColor=ink;results.DrawMode=DrawMode.OwnerDrawFixed;results.ItemHeight=68;results.IntegralHeight=false;results.AccessibleName="Search results";results.DrawItem+=DrawResult;Controls.Add(results);
  empty.SetBounds(62,278,516,116);empty.TextAlign=ContentAlignment.MiddleCenter;empty.ForeColor=muted;empty.Font=new Font("Segoe UI",12);Controls.Add(empty);empty.BringToFront();
  Controls.Add(new Label{Text="Enter to open   /   Esc to close",Location=new Point(28,529),Size=new Size(310,24),ForeColor=muted,Font=new Font("Segoe UI",9)});
  open.Text="Open app";open.SetBounds(479,518,133,40);open.FlatStyle=FlatStyle.Flat;open.FlatAppearance.BorderSize=0;open.BackColor=Color.FromArgb(112,196,248);open.ForeColor=Color.FromArgb(14,31,44);open.Enabled=false;open.Click+=delegate{OpenSelected();};Controls.Add(open);AcceptButton=open;
  Button cancel=new Button{Text="Close",Location=new Point(365,518),Size=new Size(102,40),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel,BackColor=Color.FromArgb(34,41,52),ForeColor=ink};cancel.FlatAppearance.BorderSize=0;cancel.Click+=delegate{DialogResult=DialogResult.Cancel;Close();};Controls.Add(cancel);CancelButton=cancel;
  catalog=AppSearch.Catalog();query.TextChanged+=delegate{RefreshResults();};
  query.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Down&&results.Items.Count>0){e.SuppressKeyPress=true;results.Focus();}};results.DoubleClick+=delegate{OpenSelected();};
  results.SelectedIndexChanged+=delegate{SearchEntry entry=results.SelectedItem as SearchEntry;open.Enabled=entry!=null;open.Text=entry!=null&&entry.Window!=IntPtr.Zero?"Switch to window":"Open app";};
  Shown+=delegate{results.ItemHeight=(int)Math.Round(68*CreateGraphicsDpi());query.Focus();};AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ResumeLayout(true);RefreshResults();
 }
 float CreateGraphicsDpi(){using(Graphics g=CreateGraphics())return g.DpiX/96f;}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);}
 void RefreshResults(){
  results.BeginUpdate();results.Items.Clear();results.Items.AddRange(AppSearch.Find(catalog,query.Text).ToArray());results.EndUpdate();if(results.Items.Count>0)results.SelectedIndex=0;else open.Enabled=false;
  bool blank=query.Text.Trim().Length==0;status.Text=blank?"APP SEARCH":results.Items.Count==0?"NO MATCHES":results.Items.Count+" RESULTS";empty.Visible=results.Items.Count==0;
  empty.Text=blank?"What would you like to open?\n\nTry Minecraft, a browser, or an open window.":"No apps found\n\nTry a shorter name or check Installed apps.";
 }
 void DrawResult(object sender,DrawItemEventArgs e){
  if(e.Index<0)return;SearchEntry entry=(SearchEntry)results.Items[e.Index];float s=e.Graphics.DpiX/96f;bool selected=(e.State&DrawItemState.Selected)!=0;
  using(SolidBrush background=new SolidBrush(BackColor))e.Graphics.FillRectangle(background,e.Bounds);Rectangle card=new Rectangle(e.Bounds.X,e.Bounds.Y+2,e.Bounds.Width-2,e.Bounds.Height-4);
  using(SolidBrush fill=new SolidBrush(selected?Color.FromArgb(39,62,82):Color.FromArgb(29,35,44)))e.Graphics.FillRectangle(fill,card);
  if(selected)using(SolidBrush accent=new SolidBrush(Color.FromArgb(112,196,248)))e.Graphics.FillRectangle(accent,card.Left,card.Top,3*s,card.Height);
  Bitmap icon;if(!icons.TryGetValue(entry,out icon)){icon=entry.Window!=IntPtr.Zero?Native.WindowIcon(entry.Window):new PinnedApp(entry.File).GetIcon();icons.Add(entry,icon);}
  e.Graphics.DrawImage(icon,new Rectangle(card.Left+(int)(16*s),card.Top+(int)(14*s),(int)(32*s),(int)(32*s)));
  Rectangle title=new Rectangle(card.Left+(int)(62*s),card.Top+(int)(9*s),card.Width-(int)(80*s),(int)(25*s));
  TextRenderer.DrawText(e.Graphics,entry.Name,Font,title,ink,TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
  string detail=entry.Window!=IntPtr.Zero?"Open window - switch back in":entry.File.StartsWith("shell:AppsFolder",StringComparison.OrdinalIgnoreCase)?"Installed app":"App shortcut";
  using(Font small=new Font("Segoe UI",9))TextRenderer.DrawText(e.Graphics,detail,small,new Rectangle(title.Left,card.Top+(int)(35*s),title.Width,(int)(21*s)),muted,TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
  if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
 }
 void OpenSelected(){Selected=results.SelectedItem as SearchEntry;if(Selected!=null){DialogResult=DialogResult.OK;Close();}}
 protected override void Dispose(bool disposing){if(disposing)foreach(Bitmap icon in icons.Values)icon.Dispose();base.Dispose(disposing);}
}
static class AppSearch {
 static List<SearchEntry> shortcuts;static DateTime indexed;
 static object Com(object obj,string name,System.Reflection.BindingFlags flags,params object[] args){return obj.GetType().InvokeMember(name,flags,null,obj,args);}
 static void Installed(List<SearchEntry> found){
  object shell=null,folder=null,items=null;
  try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));folder=Com(shell,"NameSpace",System.Reflection.BindingFlags.InvokeMethod,"shell:AppsFolder");if(folder==null)return;
   items=Com(folder,"Items",System.Reflection.BindingFlags.InvokeMethod);int count=Convert.ToInt32(Com(items,"Count",System.Reflection.BindingFlags.GetProperty));
   for(int n=0;n<count;n++){object item=null;try{item=Com(items,"Item",System.Reflection.BindingFlags.InvokeMethod,n);string name=Convert.ToString(Com(item,"Name",System.Reflection.BindingFlags.GetProperty));string id=Convert.ToString(Com(item,"ExtendedProperty",System.Reflection.BindingFlags.InvokeMethod,"System.AppUserModel.ID"));if(!String.IsNullOrEmpty(name)&&!String.IsNullOrEmpty(id))found.Add(new SearchEntry{Name=name,File="shell:AppsFolder\\"+id});}catch{}finally{if(item!=null)Marshal.ReleaseComObject(item);}}
  }catch{}finally{foreach(object obj in new[]{items,folder,shell})if(obj!=null)Marshal.ReleaseComObject(obj);}
 }
 static void Scan(string folder,List<SearchEntry> found){
  try{foreach(string path in Directory.GetFiles(folder)){string ext=Path.GetExtension(path);if(ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase)||ext.Equals(".appref-ms",StringComparison.OrdinalIgnoreCase)||ext.Equals(".url",StringComparison.OrdinalIgnoreCase))found.Add(new SearchEntry{Name=Path.GetFileNameWithoutExtension(path),File=path});}
   foreach(string sub in Directory.GetDirectories(folder))if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)==0)Scan(sub,found);
  }catch(UnauthorizedAccessException){}catch(IOException){}
 }
 public static List<SearchEntry> Catalog(){
  if(shortcuts==null||(DateTime.UtcNow-indexed).TotalMinutes>2){shortcuts=new List<SearchEntry>();Installed(shortcuts);Scan(Environment.GetFolderPath(Environment.SpecialFolder.Programs),shortcuts);Scan(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),shortcuts);indexed=DateTime.UtcNow;}
  List<SearchEntry> result=new List<SearchEntry>();
  foreach(IntPtr h in Native.Windows(Process.GetCurrentProcess().Id))result.Add(new SearchEntry{Name=Native.Title(h),Window=h});
  result.AddRange(Preferences.Pins.Concat(Preferences.Groups.SelectMany(g=>g.Apps)).Select(a=>new SearchEntry{Name=a.Name,File=a.Path}));result.AddRange(shortcuts);
  result.Add(new SearchEntry{Name="Windows Settings",File="ms-settings:"});result.Add(new SearchEntry{Name="File Explorer",File="explorer.exe"});result.Add(new SearchEntry{Name="Notepad",File="notepad.exe"});
  return result.GroupBy(e=>e.Window==IntPtr.Zero?e.File:"window:"+e.Window,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();
 }
 public static List<SearchEntry> Find(IEnumerable<SearchEntry> catalog,string query){
  string[] words=query.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);if(words.Length==0)return new List<SearchEntry>();
  return catalog.Where(e=>words.All(w=>e.Name.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0)).OrderByDescending(e=>e.Name.Equals(query.Trim(),StringComparison.OrdinalIgnoreCase)).ThenByDescending(e=>e.Name.StartsWith(query.Trim(),StringComparison.OrdinalIgnoreCase)).ThenBy(e=>e.Name,StringComparer.OrdinalIgnoreCase).Take(12).ToList();
 }
}
sealed class PinnedApp {
 public string Path,Target;
 public string Name{get{return RensGroups.NiceName(Path);}}   // RensGroups: also names websites and folders
 public PinnedApp(string path){Path=path;Target=path;
  if(RensGroups.IsWeb(path)||RensGroups.IsFolder(path)){Target="";return;}   // RensGroups: a link has no program file to match windows against
  if(System.IO.Path.GetExtension(path).Equals(".lnk",StringComparison.OrdinalIgnoreCase)){
   object shell=null,shortcut=null;
   try{Type t=Type.GetTypeFromProgID("WScript.Shell");shell=Activator.CreateInstance(t);
    shortcut=t.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{path});
    Target=(string)shortcut.GetType().InvokeMember("TargetPath",System.Reflection.BindingFlags.GetProperty,null,shortcut,null);
   }catch{}finally{if(shortcut!=null)Marshal.ReleaseComObject(shortcut);if(shell!=null)Marshal.ReleaseComObject(shell);}
  }
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct INFO{public IntPtr Icon;public int Index;public uint Attributes;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Display;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string Type;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfo(string path,uint attrs,ref INFO info,uint size,uint flags);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHParseDisplayName(string name,IntPtr context,out IntPtr pidl,uint flags,IntPtr attributes);
 [DllImport("shell32.dll",EntryPoint="SHGetFileInfoW")]static extern IntPtr SHGetFileInfoPidl(IntPtr pidl,uint attrs,ref INFO info,uint size,uint flags);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 public Bitmap GetIcon(){if(RensGroups.IsWeb(Path))return RensGroups.WebIcon();INFO i=new INFO();IntPtr pidl=IntPtr.Zero;try{if(Path.StartsWith("shell:",StringComparison.OrdinalIgnoreCase)&&SHParseDisplayName(Path,IntPtr.Zero,out pidl,0,IntPtr.Zero)==0)SHGetFileInfoPidl(pidl,0,ref i,(uint)Marshal.SizeOf(i),0x108);else SHGetFileInfo(Path,0,ref i,(uint)Marshal.SizeOf(i),0x100);if(i.Icon!=IntPtr.Zero)return Icon.FromHandle(i.Icon).ToBitmap();}catch{}finally{if(i.Icon!=IntPtr.Zero)DestroyIcon(i.Icon);if(pidl!=IntPtr.Zero)Marshal.FreeCoTaskMem(pidl);}return SystemIcons.Application.ToBitmap();}
 public static string WindowPath(IntPtr h){try{uint pid;Native.GetWindowThreadProcessId(h,out pid);using(Process p=Process.GetProcessById((int)pid))return p.MainModule.FileName;}catch{return "";}}
}
sealed class AppGroup {
 public string Name;
 public string LastSelected="";
 public int IconStyle;public Color IconColor=Color.FromArgb(177,133,245);
 public PinnedApp IconApp{get{return Apps.FirstOrDefault(a=>String.Equals(a.Path,LastSelected,StringComparison.OrdinalIgnoreCase))??Apps.FirstOrDefault();}}
 public readonly List<PinnedApp> Apps=new List<PinnedApp>();
}
static class GroupIcon {
 public static Bitmap Create(int style,Color color){
  Bitmap bitmap=new Bitmap(64,64);
  using(Graphics g=Graphics.FromImage(bitmap))using(SolidBrush fill=new SolidBrush(color)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   if(style==2){PointF[] points=new PointF[10];for(int i=0;i<10;i++){double angle=-Math.PI/2+i*Math.PI/5;float radius=i%2==0?27:12;points[i]=new PointF(32+(float)Math.Cos(angle)*radius,32+(float)Math.Sin(angle)*radius);}g.FillPolygon(fill,points);}
   else if(style==3){using(GraphicsPath heart=new GraphicsPath()){heart.AddBezier(32,55,24,48,4,35,5,21);heart.AddBezier(5,21,6,4,25,4,32,18);heart.AddBezier(32,18,39,4,58,4,59,21);heart.AddBezier(59,21,60,35,40,48,32,55);g.FillPath(fill,heart);}}
   else if(style==4){foreach(int x in new[]{7,35})foreach(int y in new[]{7,35})g.FillRectangle(fill,x,y,22,22);}
   else{using(GraphicsPath folder=new GraphicsPath()){folder.AddPolygon(new[]{new Point(5,13),new Point(26,13),new Point(32,20),new Point(59,20),new Point(59,53),new Point(5,53)});g.FillPath(fill,folder);}using(SolidBrush front=new SolidBrush(Color.FromArgb(Math.Min(255,color.R+22),Math.Min(255,color.G+22),Math.Min(255,color.B+22))))g.FillRectangle(front,5,25,54,28);}
  }return bitmap;
 }
}
sealed class GroupEditor:Form {
 readonly TextBox name=new TextBox();readonly ListView list=new ListView();
 readonly ImageList appIcons=new ImageList{ImageSize=new Size(32,32),ColorDepth=ColorDepth.Depth32Bit};
 readonly List<Bitmap> iconImages=new List<Bitmap>();readonly Label selection=new Label();
 int selectedIconStyle;readonly List<Button> shapeButtons=new List<Button>();readonly PictureBox iconPreview=new PictureBox();Color iconColor;
 readonly List<PinnedApp> candidates=new List<PinnedApp>();public AppGroup Result;public bool UngroupRequested;
 public GroupEditor(AppGroup group){
  SuspendLayout();Text=group==null?"Create app group":"Edit app group";Icon=AppIdentity.Icon;ClientSize=new Size(560,600);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(22,26,33);ForeColor=Color.FromArgb(238,244,251);
  Controls.Add(new Label{Text=group==null?"Your apps, together":"Make this group yours",Location=new Point(24,20),Size=new Size(512,40),Font=new Font("Segoe UI Semibold",20)});
  Controls.Add(new Label{Text="Keep the apps you reach for in one little home.",Location=new Point(26,65),Size=new Size(510,26),ForeColor=Color.FromArgb(152,165,183)});
  Controls.Add(new Label{Text="GROUP NAME",Location=new Point(26,109),Size=new Size(508,22),ForeColor=Color.FromArgb(112,196,248),Font=new Font("Segoe UI Semibold",9)});name.SetBounds(26,136,508,30);name.MaxLength=40;name.Text=group==null?"":group.Name;name.BackColor=Color.FromArgb(34,41,52);name.ForeColor=ForeColor;name.BorderStyle=BorderStyle.FixedSingle;name.AccessibleName="Group name";Controls.Add(name);
  iconColor=group==null?Color.FromArgb(177,133,245):group.IconColor;selectedIconStyle=group==null?0:Math.Max(0,Math.Min(4,group.IconStyle));
  Controls.Add(new Label{Text="GROUP ICON",Location=new Point(26,183),Size=new Size(508,22),ForeColor=Color.FromArgb(112,196,248),Font=new Font("Segoe UI Semibold",9)});
  iconPreview.SetBounds(26,213,64,64);iconPreview.SizeMode=PictureBoxSizeMode.Zoom;iconPreview.AccessibleName="Group icon preview";Controls.Add(iconPreview);
  Action refreshIcon=delegate{Image previous=iconPreview.Image;iconPreview.Image=selectedIconStyle==0?(group!=null&&group.IconApp!=null?group.IconApp.GetIcon():SystemIcons.Application.ToBitmap()):GroupIcon.Create(selectedIconStyle,iconColor);if(previous!=null)previous.Dispose();for(int n=0;n<shapeButtons.Count;n++){shapeButtons[n].BackColor=n==selectedIconStyle?Color.FromArgb(64,97,126):Color.FromArgb(34,41,52);shapeButtons[n].ForeColor=ForeColor;}};
  string[] shapes={"App icon","Folder","Star","Heart","Grid"};for(int i=0;i<shapes.Length;i++){int style=i;Button choice=new Button{Text=shapes[i],AccessibleName=shapes[i]+" group icon shape",Location=new Point(108+i*86,210),Size=new Size(82,32),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};choice.FlatAppearance.BorderSize=0;choice.Click+=delegate{selectedIconStyle=style;refreshIcon();};shapeButtons.Add(choice);Controls.Add(choice);}refreshIcon();
  Color[] palette={Color.FromArgb(177,133,245),Color.FromArgb(104,194,250),Color.FromArgb(101,216,173),Color.FromArgb(249,137,186),Color.FromArgb(250,181,99)};string[] colorNames={"Purple","Blue","Mint","Pink","Peach"};
  for(int i=0;i<palette.Length;i++){Color color=palette[i];Button swatch=new Button{BackColor=color,Location=new Point(108+i*45,252),Size=new Size(35,30),FlatStyle=FlatStyle.Flat,AccessibleName=colorNames[i]+" group icon",Cursor=Cursors.Hand};swatch.FlatAppearance.BorderSize=0;swatch.Click+=delegate{iconColor=color;if(selectedIconStyle==0)selectedIconStyle=1;refreshIcon();};Controls.Add(swatch);}
  Button custom=new Button{Text="Custom colour...",Location=new Point(346,250),Size=new Size(188,34),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(39,50,65),ForeColor=ForeColor};custom.FlatAppearance.BorderSize=0;custom.Click+=delegate{using(ThemeColorPicker picker=new ThemeColorPicker{Color=iconColor,FullOpen=true,AnyColor=true})if(picker.ShowDialog(this)==DialogResult.OK){iconColor=picker.Color;if(selectedIconStyle==0)selectedIconStyle=1;refreshIcon();}};Controls.Add(custom);
  selection.SetBounds(26,306,508,24);selection.ForeColor=Color.FromArgb(152,165,183);Controls.Add(selection);
  list.SetBounds(26,338,508,178);list.View=View.Details;list.HeaderStyle=ColumnHeaderStyle.None;list.CheckBoxes=true;list.FullRowSelect=true;list.HideSelection=false;list.MultiSelect=false;list.BorderStyle=BorderStyle.None;list.BackColor=Color.FromArgb(30,36,46);list.ForeColor=ForeColor;list.SmallImageList=appIcons;list.Columns.Add("Apps",475);list.AccessibleName="Apps to include in this group";list.ShowItemToolTips=true;Controls.Add(list);
  list.ItemChecked+=delegate{selection.Text="CHOOSE APPS   ·   "+list.CheckedItems.Count+" selected";};
  IEnumerable<PinnedApp> all=Preferences.Pins.Concat(Preferences.Groups.SelectMany(g=>g.Apps));
  foreach(IntPtr h in Native.Windows(Process.GetCurrentProcess().Id)){string p=PinnedApp.WindowPath(h);if(!String.IsNullOrEmpty(p))all=all.Concat(new[]{new PinnedApp(p)});}
  foreach(PinnedApp app in all)AddCandidate(app,group!=null&&group.Apps.Any(a=>Same(a.Path,app.Path)));
  selection.Text="CHOOSE APPS   ·   "+list.CheckedItems.Count+" selected";
  Button browse=new Button{Text="+ Apps",AccessibleName="Add apps to this group",Location=new Point(26,542),Size=new Size(80,38)};
  // RensGroups: a group can also hold websites and folders.
  Button addSite=new Button{Text="+ Website",AccessibleName="Add a website to this group",Location=new Point(110,542),Size=new Size(88,38)};
  addSite.Click+=delegate{string address=RensGroups.AskForWebsite(this);if(address!=null)AddCandidate(new PinnedApp(address),true);};Controls.Add(addSite);
  Button addFolder=new Button{Text="+ Folder",AccessibleName="Add a folder to this group",Location=new Point(202,542),Size=new Size(76,38)};
  addFolder.Click+=delegate{using(FolderBrowserDialog d=new FolderBrowserDialog{Description="Add a folder to this group",ShowNewFolderButton=false})if(d.ShowDialog(this)==DialogResult.OK)AddCandidate(new PinnedApp(d.SelectedPath),true);};Controls.Add(addFolder);
  browse.Click+=delegate{using(OpenFileDialog d=new OpenFileDialog{Title="Add apps to group",Filter="Programs and shortcuts|*.exe;*.lnk",DereferenceLinks=false,Multiselect=true})if(d.ShowDialog(this)==DialogResult.OK)foreach(string path in d.FileNames)AddCandidate(new PinnedApp(path),true);};Controls.Add(browse);
  Button save=new Button{Text="Save group",Location=new Point(400,542),Size=new Size(134,38)};
  save.Click+=delegate{
   string title=name.Text.Trim();if(title.Length==0){PopupMessage.Show(this,"Enter a group name.");name.Focus();return;}
   if(Preferences.Groups.Any(g=>g!=group&&Same(g.Name,title))){PopupMessage.Show(this,"A group with that name already exists.");return;}
   Result=new AppGroup{Name=title,IconStyle=selectedIconStyle,IconColor=iconColor};foreach(int i in list.CheckedIndices)Result.Apps.Add(candidates[i]);DialogResult=DialogResult.OK;Close();
  };Controls.Add(save);AcceptButton=save;
  Button cancel=new Button{Text="Cancel",Location=new Point(282,542),Size=new Size(106,38),DialogResult=DialogResult.Cancel};Controls.Add(cancel);CancelButton=cancel;
  foreach(Button button in new[]{browse,addSite,addFolder,cancel,save}){button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderSize=0;button.BackColor=Color.FromArgb(39,50,65);button.ForeColor=ForeColor;button.Cursor=Cursors.Hand;}
  save.BackColor=Color.FromArgb(112,196,248);save.ForeColor=Color.FromArgb(15,31,44);
  if(group!=null){ClientSize=new Size(560,655);Button ungroup=new Button{Text="Ungroup apps",Location=new Point(26,600),Size=new Size(150,34),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(39,50,65),ForeColor=ForeColor};ungroup.FlatAppearance.BorderSize=0;ungroup.Click+=delegate{UngroupRequested=true;DialogResult=DialogResult.OK;Close();};Controls.Add(ungroup);Controls.Add(new Label{Text="Remove this group; keep its apps pinned.",Location=new Point(190,600),Size=new Size(344,38),ForeColor=Color.FromArgb(152,165,183)});}
  cancel.Click+=delegate{DialogResult=DialogResult.Cancel;Close();};
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ResumeLayout(true);
 }
 static bool Same(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 void AddCandidate(PinnedApp app,bool selected){int index=candidates.FindIndex(a=>Same(a.Path,app.Path));if(index>=0){if(selected)list.Items[index].Checked=true;return;}candidates.Add(app);Bitmap icon=app.GetIcon();iconImages.Add(icon);appIcons.Images.Add(icon);list.Items.Add(new ListViewItem(app.Name,appIcons.Images.Count-1){Checked=selected,ToolTipText=app.Path});}
 protected override void Dispose(bool disposing){if(disposing&&iconPreview.Image!=null){iconPreview.Image.Dispose();iconPreview.Image=null;}base.Dispose(disposing);if(disposing){appIcons.Dispose();foreach(Bitmap icon in iconImages)icon.Dispose();}}
}
static class Preferences {
 public static string Folder=RecoveryRecord.Folder;
 public static int OpacityPercent=100;
 public static readonly Color DefaultTint=Color.FromArgb(28,30,36);
 public static Color BackgroundTint=DefaultTint;
 public static bool AppsAtEnd;
 // RensGroups: windows of the same program share one button. On unless stacking.txt says "off".
 public static bool StackWindows=true;
 public static void SaveStacking(){Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"stacking.txt"),StackWindows?"on":"off");}
 public static readonly List<PinnedApp> Pins=new List<PinnedApp>();
 public static readonly List<AppGroup> Groups=new List<AppGroup>();
 static string Encode(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));}
 static string Decode(string s){return Encoding.UTF8.GetString(Convert.FromBase64String(s));}
 public static void SaveGroups(){Directory.CreateDirectory(Folder);File.WriteAllLines(Path.Combine(Folder,"groups.txt"),Groups.Select(g=>String.Join("|",new[]{Encode(g.Name),"@"+Encode(g.LastSelected??"")}.Concat(g.Apps.Select(a=>Encode(a.Path))))).ToArray());File.WriteAllLines(Path.Combine(Folder,"group-icons.txt"),Groups.Select(g=>Encode(g.Name)+"|"+g.IconStyle+"|"+(g.IconColor.ToArgb()&0xFFFFFF).ToString("X6")).ToArray());}
 public static bool Grouped(PinnedApp app){return Groups.Any(g=>g.Apps.Any(a=>String.Equals(a.Path,app.Path,StringComparison.OrdinalIgnoreCase)||(!String.IsNullOrEmpty(a.Target)&&String.Equals(a.Target,app.Target,StringComparison.OrdinalIgnoreCase))));}
 public static void Load(){
  Directory.CreateDirectory(Folder);Pins.Clear();OpacityPercent=100;int n;
  Groups.Clear();string groups=Path.Combine(Folder,"groups.txt");if(File.Exists(groups))foreach(string line in File.ReadAllLines(groups))try{string[] fields=line.Split('|');AppGroup g=new AppGroup{Name=Decode(fields[0])};foreach(string p in fields.Skip(1)){if(p.StartsWith("@"))g.LastSelected=Decode(p.Substring(1));else g.Apps.Add(new PinnedApp(Decode(p)));}Groups.Add(g);}catch{}
  string icons=Path.Combine(Folder,"group-icons.txt");if(File.Exists(icons))foreach(string line in File.ReadAllLines(icons))try{string[] fields=line.Split('|');int style,rgb;if(fields.Length!=3||!Int32.TryParse(fields[1],out style)||style<0||style>4||fields[2].Length!=6||!Int32.TryParse(fields[2],System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out rgb))continue;AppGroup group=Groups.FirstOrDefault(g=>g.Name==Decode(fields[0]));if(group!=null){group.IconStyle=style;group.IconColor=Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}}catch(FormatException){}
  string alignment=Path.Combine(Folder,"alignment.txt");AppsAtEnd=File.Exists(alignment)&&File.ReadAllText(alignment).Trim()=="end";
  string stacking=Path.Combine(Folder,"stacking.txt");StackWindows=!(File.Exists(stacking)&&File.ReadAllText(stacking).Trim()=="off");
  string opacity=Path.Combine(Folder,"opacity.txt");if(File.Exists(opacity)&&Int32.TryParse(File.ReadAllText(opacity),out n))OpacityPercent=Math.Max(35,Math.Min(100,n));
  BackgroundTint=DefaultTint;string tint=Path.Combine(Folder,"tint.txt");
  if(File.Exists(tint)){string hex=File.ReadAllText(tint).Trim();if(hex.Length==6&&Int32.TryParse(hex,System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out n))BackgroundTint=Color.FromArgb(255,(n>>16)&255,(n>>8)&255,n&255);}
  string file=Path.Combine(Folder,"pins.txt");
  if(File.Exists(file)){foreach(string line in File.ReadAllLines(file))try{Add(Encoding.UTF8.GetString(Convert.FromBase64String(line)));}catch{}}
  else{string native=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");if(Directory.Exists(native))foreach(string p in Directory.GetFiles(native,"*.lnk"))Add(p);SavePins();}
 }
 public static void Add(string path){if(!Pins.Any(p=>String.Equals(p.Path,path,StringComparison.OrdinalIgnoreCase)))Pins.Add(new PinnedApp(path));}
 public static void SavePins(){Directory.CreateDirectory(Folder);File.WriteAllLines(Path.Combine(Folder,"pins.txt"),Pins.Select(p=>Convert.ToBase64String(Encoding.UTF8.GetBytes(p.Path))).ToArray());}
 public static void SetOpacity(int value){OpacityPercent=Math.Max(35,Math.Min(100,value));Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"opacity.txt"),OpacityPercent.ToString());}
 public static void SetAlignment(bool atEnd){Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"alignment.txt"),atEnd?"end":"start");AppsAtEnd=atEnd;}
 public static void SetTint(Color color){Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"tint.txt"),(color.ToArgb()&0xFFFFFF).ToString("X6",System.Globalization.CultureInfo.InvariantCulture));BackgroundTint=Color.FromArgb(255,color.R,color.G,color.B);}
}
static class Native {
 public delegate void WindowEvent(IntPtr hook,uint kind,IntPtr window,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")]public static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,WindowEvent callback,uint process,uint thread,uint flags);
 [DllImport("user32.dll")]public static extern bool UnhookWinEvent(IntPtr hook);
 [DllImport("user32.dll")]public static extern bool IsZoomed(IntPtr window);
 [DllImport("user32.dll")]public static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
 [StructLayout(LayoutKind.Sequential)] public struct RECT {
  public int L,T,R,B;
  public RECT(Rectangle r){L=r.Left;T=r.Top;R=r.Right;B=r.Bottom;}
  public Rectangle Rectangle{get{return Rectangle.FromLTRB(L,T,R,B);}}
 }
 [StructLayout(LayoutKind.Sequential)] public struct ABD {
  public uint Size;public IntPtr Window;public uint Callback,Edge;public RECT Rect;public IntPtr Param;
 }
 [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO {public int Size;public RECT Monitor,Work;public uint Flags;}
 public delegate bool EnumProc(IntPtr h,IntPtr p);
 [DllImport("shell32.dll")] public static extern UIntPtr SHAppBarMessage(uint m,ref ABD d);
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb,IntPtr p);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c,string t);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out RECT rect);
 [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int c);
 [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h,int i);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(Point p,uint f);
 [DllImport("user32.dll",CharSet=CharSet.Auto)] public static extern bool GetMonitorInfo(IntPtr h,ref MONITORINFO m);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint f);
 [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int a,out int value,int size);
 public static ABD Data(IntPtr h){return new ABD{Size=(uint)Marshal.SizeOf(typeof(ABD)),Window=h};}
 public static uint State(){ABD d=Data(FindWindow("Shell_TrayWnd",null));return (uint)SHAppBarMessage(4,ref d).ToUInt64();}
 public static void SetState(uint s){ABD d=Data(FindWindow("Shell_TrayWnd",null));d.Param=new IntPtr(s);SHAppBarMessage(10,ref d);}
 public static string Class(IntPtr h){StringBuilder s=new StringBuilder(256);GetClassName(h,s,s.Capacity);return s.ToString();}
 public static string Title(IntPtr h){StringBuilder s=new StringBuilder(1024);GetWindowText(h,s,s.Capacity);return s.ToString();}
 public static List<IntPtr> ShellBars(){
  List<IntPtr>a=new List<IntPtr>();EnumWindows(delegate(IntPtr h,IntPtr p){
   string c=Class(h);if(c=="Shell_TrayWnd"||c=="Shell_SecondaryTrayWnd")a.Add(h);return true;
  },IntPtr.Zero);return a;
 }
 public static List<IntPtr> ReplacedShellBars(){return ShellBars().Where(h=>MonitorFromWindow(h,2)==MonitorFromPoint(new Point(0,0),1)).ToList();}
 public static Rectangle Monitor(bool work){
  MONITORINFO m=new MONITORINFO();m.Size=Marshal.SizeOf(typeof(MONITORINFO));
  if(!GetMonitorInfo(MonitorFromPoint(new Point(0,0),1),ref m))throw new Exception("Primary monitor unavailable.");
  return work?m.Work.Rectangle:m.Monitor.Rectangle;
 }
 public static void RemoveBar(IntPtr h){ABD d=Data(h);SHAppBarMessage(1,ref d);}
 public static List<IntPtr> Windows(int ownPid){
  List<IntPtr>result=new List<IntPtr>();
  EnumWindows(delegate(IntPtr h,IntPtr p){
   uint pid;GetWindowThreadProcessId(h,out pid);
   if(pid==ownPid||!IsWindowVisible(h)||String.IsNullOrWhiteSpace(Title(h)))return true;
   long ex=GetWindowLongPtr(h,-20).ToInt64();
   if((ex&0x80)!=0||((ex&0x40000)==0&&GetWindow(h,4)!=IntPtr.Zero))return true;
   string c=Class(h);if(c=="Shell_TrayWnd"||c=="Shell_SecondaryTrayWnd"||c=="Progman"||c=="WorkerW")return true;
   int cloaked;if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return true;
   result.Add(h);return true;
  },IntPtr.Zero);return result;
 }
 [DllImport("user32.dll",EntryPoint="GetClassLongPtrW")] static extern IntPtr GetClassLongPtr(IntPtr h,int index);
[DllImport("user32.dll",CharSet=CharSet.Auto)] static extern IntPtr SendMessageTimeout(IntPtr h,uint m,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
public static Bitmap WindowIcon(IntPtr h) {
 try{
  IntPtr icon;SendMessageTimeout(h,0x7F,new IntPtr(2),IntPtr.Zero,2,80,out icon);
  if(icon==IntPtr.Zero)SendMessageTimeout(h,0x7F,IntPtr.Zero,IntPtr.Zero,2,80,out icon);
  if(icon==IntPtr.Zero)icon=GetClassLongPtr(h,-14);
  if(icon!=IntPtr.Zero)return Icon.FromHandle(icon).ToBitmap();
  uint pid;GetWindowThreadProcessId(h,out pid);
  using(Process p=Process.GetProcessById((int)pid))using(Icon i=Icon.ExtractAssociatedIcon(p.MainModule.FileName))if(i!=null)return i.ToBitmap();
 }catch{}
 return SystemIcons.Application.ToBitmap();
}
public static void Activate(IntPtr h){if(!IsWindow(h))return;if(IsIconic(h))ShowWindow(h,9);SetForegroundWindow(h);}
}
sealed class RecoveryRecord {
 public string Token;public uint State;public long Bar;
 public Dictionary<long,bool> Visible=new Dictionary<long,bool>();
 public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TaskbarCompass");
 public static readonly string FileName=Path.Combine(Folder,"recovery.txt");
 public void Save(){
  Directory.CreateDirectory(Folder);List<string>lines=new List<string>{Token,State.ToString(),Bar.ToString()};
  lines.AddRange(Visible.Select(x=>x.Key+":"+(x.Value?"1":"0")));File.WriteAllLines(FileName,lines.ToArray());
 }
 public static RecoveryRecord Load(){
  string[]s=File.ReadAllLines(FileName);
  RecoveryRecord r=new RecoveryRecord{Token=s[0],State=UInt32.Parse(s[1]),Bar=Int64.Parse(s[2])};
  foreach(string line in s.Skip(3)){string[]bits=line.Split(':');r.Visible.Add(Int64.Parse(bits[0]),bits[1]=="1");}return r;
 }
 public void Restore(){
  Native.RemoveBar(new IntPtr(Bar));Native.SetState(State);
  foreach(IntPtr h in Native.ShellBars()){bool visible;if(!Visible.TryGetValue(h.ToInt64(),out visible))visible=true;Native.ShowWindow(h,visible?4:0);}
 }
 public static string Event(string token,string suffix){return @"Local\TaskbarCompass."+token+"."+suffix;}
 public void Clear(){try{if(File.Exists(FileName)&&Load().Token==Token)File.Delete(FileName);}catch{}}
}
sealed class Session:IDisposable {
 public RecoveryRecord Record;EventWaitHandle ready,beat,stop,done;Process watcher;bool disposed;
 public void Begin(IntPtr bar){
  if(Native.FindWindow("Shell_TrayWnd",null)==IntPtr.Zero)throw new Exception("Windows taskbar not found. Nothing was hidden.");
  if(File.Exists(RecoveryRecord.FileName)){RecoveryRecord old=RecoveryRecord.Load();old.Restore();old.Clear();}
  Record=new RecoveryRecord{Token=Guid.NewGuid().ToString("N"),State=Native.State(),Bar=bar.ToInt64()};
  foreach(IntPtr h in Native.ShellBars())Record.Visible[h.ToInt64()]=Native.IsWindowVisible(h);
  Record.Save();
  DiagnosticLog.Write("Session begin; displays="+String.Join(";",Screen.AllScreens.Select(s=>(s.Primary?"primary ":"secondary ")+s.Bounds+" work="+s.WorkingArea)));
  ready=new EventWaitHandle(false,EventResetMode.ManualReset,RecoveryRecord.Event(Record.Token,"ready"));
  beat=new EventWaitHandle(false,EventResetMode.AutoReset,RecoveryRecord.Event(Record.Token,"beat"));
  stop=new EventWaitHandle(false,EventResetMode.ManualReset,RecoveryRecord.Event(Record.Token,"stop"));
  done=new EventWaitHandle(false,EventResetMode.ManualReset,RecoveryRecord.Event(Record.Token,"done"));
  watcher=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--watchdog "+Process.GetCurrentProcess().Id+" "+Record.Token){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
  if(!ready.WaitOne(6000))throw new Exception("Recovery watchdog did not become ready. Nothing was hidden.");
  beat.Set();Native.SetState(Record.State|1);HideNative();
 }
 public bool Tick(){if(disposed||watcher==null||watcher.HasExited||stop.WaitOne(0)){DiagnosticLog.Write("Session stopping: recovery watchdog exited or requested restoration.");return false;}beat.Set();HideNative();return true;}
 void HideNative(){foreach(IntPtr h in Native.ReplacedShellBars())if(Native.IsWindowVisible(h))Native.ShowWindow(h,0);}
 public void Dispose(){
  if(disposed)return;disposed=true;
  DiagnosticLog.Write("Session cleanup requested.");
  if(Record!=null){
   if(done!=null)done.Set();
   bool restored=watcher!=null&&watcher.WaitForExit(4000)&&watcher.ExitCode==0;
   // A successful process exit alone is not proof that recovery completed.
   bool pending=false;
   try{pending=File.Exists(RecoveryRecord.FileName)&&RecoveryRecord.Load().Token==Record.Token;}catch{pending=true;}
   if(!restored||pending){Record.Restore();Record.Clear();}
  }
  foreach(EventWaitHandle e in new[]{ready,beat,stop,done})if(e!=null)e.Dispose();if(watcher!=null)watcher.Dispose();
 }
 public static int Watch(int parentId,string token){
  RecoveryRecord r=RecoveryRecord.Load();if(r.Token!=token)return 2;
  using(EventWaitHandle ready=EventWaitHandle.OpenExisting(RecoveryRecord.Event(token,"ready")))
  using(EventWaitHandle beat=EventWaitHandle.OpenExisting(RecoveryRecord.Event(token,"beat")))
  using(EventWaitHandle stop=EventWaitHandle.OpenExisting(RecoveryRecord.Event(token,"stop")))
  using(EventWaitHandle done=EventWaitHandle.OpenExisting(RecoveryRecord.Event(token,"done"))){
   Process parent=null;try{parent=Process.GetProcessById(parentId);}catch{}
   DiagnosticLog.Write("Watchdog started for process "+parentId);ready.Set();Stopwatch silence=Stopwatch.StartNew();
   try{while(parent!=null&&!parent.HasExited&&!done.WaitOne(200)){
    if(beat.WaitOne(0))silence.Restart();
    if(silence.ElapsedMilliseconds>=15000){DiagnosticLog.Write("No UI heartbeat for 15 seconds; restoring Windows taskbars.");break;}
   }}finally{DiagnosticLog.Write("Watchdog restoring Windows taskbars; parentExited="+(parent==null||parent.HasExited));stop.Set();r.Restore();Thread.Sleep(350);r.Restore();r.Clear();if(parent!=null)parent.Dispose();}
  }return 0;
 }
 public static void EmergencyRestore(){
  if(!File.Exists(RecoveryRecord.FileName)){PopupMessage.Show("No active replacement session needs restoration.","Taskbar Compass");return;}
  RecoveryRecord r=RecoveryRecord.Load();
  try{using(EventWaitHandle e=EventWaitHandle.OpenExisting(RecoveryRecord.Event(r.Token,"stop")))e.Set();}catch(WaitHandleCannotBeOpenedException){}
  r.Restore();r.Clear();
  DiagnosticLog.Write("Emergency restoration completed.");
 }
}
class WindowButton:Button {
 public IntPtr Target;public Bitmap AppIcon;public bool Active,Vertical;
 public int Count;   // RensGroups: how many windows this button stands for (drawn when 2 or more)
 public WindowButton(IntPtr target){
  Target=target;AppIcon=Native.WindowIcon(target);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Margin=new Padding(3);TabStop=true;
 }
 protected override void OnPaint(PaintEventArgs e){
  Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  g.Clear(Color.FromArgb(28,30,36));
  int side=(int)(Math.Min(Width,Height)*0.56);
  if(AppIcon!=null)g.DrawImage(AppIcon,new Rectangle((Width-side)/2,(Height-side)/2,side,side));
  if(Target!=IntPtr.Zero)using(Pen p=new Pen(Active?Color.FromArgb(104,194,250):Color.FromArgb(145,149,157),Active?3:2)){
   int len=Active?Math.Max(12,Width/3):Math.Max(5,Width/9);
   if(Vertical)g.DrawLine(p,2,(Height-len)/2,2,(Height+len)/2);
   else g.DrawLine(p,(Width-len)/2,Height-3,(Width+len)/2,Height-3);
  }
  RensGroups.DrawCount(g,this,Count);
  if(Focused)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4),Color.LightGray,BackColor);
 }
 protected override void Dispose(bool d){if(d&&AppIcon!=null)AppIcon.Dispose();base.Dispose(d);}
}
sealed class GroupButton:WindowButton {
 string iconPath;
 public GroupButton():base(IntPtr.Zero){}
 public void SetGroup(AppGroup group){PinnedApp app=group.IconApp;string next=group.IconStyle==0?(app==null?"default":app.Path):"custom:"+group.IconStyle+":"+group.IconColor.ToArgb();if(iconPath==next)return;Bitmap replacement=group.IconStyle!=0?GroupIcon.Create(group.IconStyle,group.IconColor):app==null?SystemIcons.Application.ToBitmap():app.GetIcon();if(IsDisposed){replacement.Dispose();return;}Bitmap previous=AppIcon;AppIcon=replacement;iconPath=next;if(previous!=null)previous.Dispose();Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);float s=e.Graphics.DpiX/96f;float x=Width/2f+5*s,y=Height/2f+3*s;
  using(SolidBrush fill=new SolidBrush(Color.FromArgb(22,26,33)))e.Graphics.FillEllipse(fill,x-2*s,y-2*s,15*s,15*s);
  using(Pen pen=new Pen(Color.FromArgb(112,196,248),Math.Max(1,1.3f*s))){e.Graphics.DrawRectangle(pen,x+3*s,y,8*s,8*s);e.Graphics.DrawRectangle(pen,x,y+3*s,8*s,8*s);}
 }
}
static class WindowsQuickSettings {
 [StructLayout(LayoutKind.Sequential)]public struct Keyboard {public ushort Key,Scan;public uint Flags,Time;public UIntPtr Extra;}
 [StructLayout(LayoutKind.Explicit,Size=32)]public struct InputData {[FieldOffset(0)]public Keyboard Keyboard;}
 [StructLayout(LayoutKind.Sequential)]public struct Input {public uint Type;public InputData Data;}
 [DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,Input[] input,int size);
 static Input Key(ushort key,bool up){return new Input{Type=1,Data=new InputData{Keyboard=new Keyboard{Key=key,Flags=up?2u:0u}}};}
 public static Input[] Shortcut(){return new[]{Key(0x5B,false),Key(0x41,false),Key(0x41,true),Key(0x5B,true)};}
 public static void Open(){Input[] keys=Shortcut();if(SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(Input)))!=keys.Length){Input[] release={Key(0x41,true),Key(0x5B,true)};SendInput(2,release,Marshal.SizeOf(typeof(Input)));throw new Exception("Windows couldn't open quick settings. You can also press Windows + A.");}}
}
sealed class QuickSettingsButton:Button {
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float scale=Math.Min(Width/64f,Height/36f);g.TranslateTransform((Width-64*scale)/2,(Height-36*scale)/2);g.ScaleTransform(scale,scale);
  using(Pen pen=new Pen(ForeColor,1.8f))using(SolidBrush ink=new SolidBrush(ForeColor)){
   g.DrawArc(pen,7,8,24,24,220,100);g.DrawArc(pen,11,12,16,16,220,100);g.DrawArc(pen,15,16,8,8,220,100);g.FillEllipse(ink,17.5f,22,3,3);
   g.DrawPolygon(pen,new[]{new PointF(37,15),new PointF(42,15),new PointF(47,10),new PointF(47,26),new PointF(42,21),new PointF(37,21)});
   g.DrawArc(pen,46,12,10,12,-65,130);g.DrawArc(pen,46,8,17,20,-65,130);
  }
 }
}
sealed class LauncherButton:Button {
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);int size=(int)(Math.Min(Width,Height)*0.44),gap=Math.Max(2,size/10),part=(size-gap)/2;
  int x=(Width-size)/2,y=(Height-size)/2;
  using(SolidBrush b=new SolidBrush(Color.FromArgb(104,194,250))){
   e.Graphics.FillRectangle(b,x,y,part,part);e.Graphics.FillRectangle(b,x+part+gap,y,part,part);
   e.Graphics.FillRectangle(b,x,y+part+gap,part,part);e.Graphics.FillRectangle(b,x+part+gap,y+part+gap,part,part);
  }
 }
}sealed class BatteryMeter:Control {
 [StructLayout(LayoutKind.Sequential)]struct POWER {public byte AC,Flags,Percent,SystemFlag;public uint Life,FullLife;}
 [DllImport("kernel32.dll")]static extern bool GetSystemPowerStatus(out POWER p);
 POWER power;bool available;public bool Vertical=true;
 public BatteryMeter(){DoubleBuffered=true;Font=new Font("Segoe UI",8.5f);AccessibleName="Laptop battery";BackColor=Color.FromArgb(28,30,36);ForeColor=Color.FromArgb(235,239,245);}
 string ChargeText{get{return !available?"Unknown":power.Flags==128?"No battery":power.Percent>100?"Unknown":power.Percent+"%";}}
 string StatusText{get{return !available?"Unavailable":power.Flags==128?(power.AC==1?"Plugged in":"No battery"):power.Flags!=255&&(power.Flags&8)!=0?"Charging":power.AC==1?"Plugged in":power.AC==0?"On battery":"Power unknown";}}
 public void UpdateReading(){available=GetSystemPowerStatus(out power);AccessibleDescription="Battery "+ChargeText+", "+StatusText;Text=AccessibleDescription;Invalidate();}
 public static void ValidateReadings(){
 using(BatteryMeter b=new BatteryMeter()){
  b.available=true;b.power=new POWER{AC=1,Flags=8,Percent=42};
  if(b.ChargeText!="42%"||b.StatusText!="Charging")throw new Exception("Charging battery status is wrong.");
  b.power=new POWER{AC=0,Flags=0,Percent=17};
  if(b.ChargeText!="17%"||b.StatusText!="On battery")throw new Exception("Discharging battery status is wrong.");
  b.power=new POWER{AC=1,Flags=128,Percent=255};
  if(b.ChargeText!="No battery")throw new Exception("Absent battery status is wrong.");
  b.power=new POWER{AC=255,Flags=255,Percent=255};
  if(b.ChargeText!="Unknown"||b.StatusText!="Power unknown")throw new Exception("Unknown battery status is wrong.");
 }
}
public static string ReadText(){using(BatteryMeter b=new BatteryMeter()){b.UpdateReading();return b.Text;}}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);Graphics g=e.Graphics;float s=g.DpiX/96f;int w=(int)(Vertical?38*s:29*s),h=(int)(11*s);
  int x=Vertical?(Width-w)/2:(int)(5*s),y=(int)(Vertical?3*s:11*s);
  using(Pen border=new Pen(Color.FromArgb(184,192,199),Math.Max(1,s))){
   g.DrawRectangle(border,x,y,w,h);g.DrawLine(border,x+w+2*s,y+3*s,x+w+2*s,y+h-3*s);
  }
  bool known=available&&(power.Flags&128)==0&&power.Percent<=100;
  if(known)using(SolidBrush fill=new SolidBrush(power.Percent<=20?Color.FromArgb(242,186,83):Color.FromArgb(127,209,171)))
   g.FillRectangle(fill,x+2*s,y+2*s,Math.Max(0,(w-4*s)*power.Percent/100f),h-4*s);
  using(SolidBrush text=new SolidBrush(ForeColor))using(StringFormat center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
   RectangleF charge=Vertical?new RectangleF(0,17*s,Width,17*s):new RectangleF(37*s,3*s,Width-37*s,25*s);
   RectangleF status=Vertical?new RectangleF(0,35*s,Width,20*s):new RectangleF(0,28*s,Width,20*s);
   g.DrawString(ChargeText,Font,text,charge,center);g.DrawString(StatusText,Font,text,status,center);
  }
 }
}
sealed class BertReaction:Form {
 readonly System.Windows.Forms.Timer expiry=new System.Windows.Forms.Timer{Interval=6000};
 public BertReaction(string message,string emojis){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;BackColor=PopupTheme.Background;ForeColor=PopupTheme.Ink;ClientSize=new Size(330,104);Font=new Font("Segoe UI",11);Controls.Add(new Label{Text=emojis+"  "+message,Dock=DockStyle.Fill,Padding=new Padding(22,16,16,16),TextAlign=ContentAlignment.MiddleLeft});AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;Paint+=delegate(object sender,PaintEventArgs e){using(Pen border=new Pen(PopupTheme.Accent,2))e.Graphics.DrawRectangle(border,1,1,ClientSize.Width-3,ClientSize.Height-3);};expiry.Tick+=delegate{Close();};Shown+=delegate{expiry.Start();};}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{CreateParams p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
 protected override void Dispose(bool disposing){if(disposing)expiry.Dispose();base.Dispose(disposing);}
 public void ShowBeside(Control anchor,Edge edge){
  Rectangle a=anchor.RectangleToScreen(anchor.ClientRectangle),work=Screen.FromControl(anchor).WorkingArea;int gap=8;
  int x=edge==Edge.Left?a.Right+gap:edge==Edge.Right?a.Left-Width-gap:a.Right-Width;
  int y=edge==Edge.Top?a.Bottom+gap:edge==Edge.Bottom?a.Top-Height-gap:a.Top;
  Location=new Point(Math.Max(work.Left,Math.Min(x,work.Right-Width)),Math.Max(work.Top,Math.Min(y,work.Bottom-Height)));Show(anchor.FindForm());
 }
}
sealed class BarBackground:Form {
 public BarBackground(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;BackColor=Color.FromArgb(28,30,36);}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{CreateParams p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
 protected override void WndProc(ref Message m){if(m.Msg==0x21){m.Result=new IntPtr(3);return;}base.WndProc(ref m);}
}
sealed class Bar:Form {
 IntPtr moveHook;Native.WindowEvent moveCallback;
 public static Rectangle AvoidTaskbar(Rectangle window,Rectangle bar,Rectangle work,Edge edge){
  if(!window.IntersectsWith(bar))return window;
  Rectangle safe=work;
  if(edge==Edge.Left)safe=Rectangle.FromLTRB(Math.Max(work.Left,bar.Right),work.Top,work.Right,work.Bottom);
  if(edge==Edge.Right)safe=Rectangle.FromLTRB(work.Left,work.Top,Math.Min(work.Right,bar.Left),work.Bottom);
  if(edge==Edge.Top)safe=Rectangle.FromLTRB(work.Left,Math.Max(work.Top,bar.Bottom),work.Right,work.Bottom);
  if(edge==Edge.Bottom)safe=Rectangle.FromLTRB(work.Left,work.Top,work.Right,Math.Min(work.Bottom,bar.Top));
  if(safe.Width<=0||safe.Height<=0)return window;
  int width=Math.Min(window.Width,safe.Width),height=Math.Min(window.Height,safe.Height);
  return new Rectangle(Math.Max(safe.Left,Math.Min(window.Left,safe.Right-width)),Math.Max(safe.Top,Math.Min(window.Top,safe.Bottom-height)),width,height);
 }
 void KeepDraggedWindowClear(IntPtr window){
  if(closing||!ready||window==IntPtr.Zero||Native.IsIconic(window)||Native.IsZoomed(window))return;
  if(Native.MonitorFromWindow(window,2)!=Native.MonitorFromPoint(new Point(0,0),1))return;
  if(!Native.Windows(Process.GetCurrentProcess().Id).Contains(window))return;
  Native.RECT rect;if(!Native.GetWindowRect(window,out rect))return;
  Rectangle next=AvoidTaskbar(rect.Rectangle,Bounds,Native.Monitor(true),edge);
  if(next!=rect.Rectangle)Native.SetWindowPos(window,IntPtr.Zero,next.X,next.Y,next.Width,next.Height,0x14);
 }
 readonly BarBackground background=new BarBackground();bool syncingBackground;
 void SyncBackground(){
  if(closing||!registered||syncingBackground)return;syncingBackground=true;
  try{background.BackColor=Preferences.BackgroundTint;background.Opacity=Preferences.OpacityPercent/100.0;background.Bounds=Bounds;background.TopMost=TopMost;
   if(!background.Visible){background.Show();BeginInvoke((Action)EnsureBackgroundOrder);}
   EnsureBackgroundOrder();
  }finally{syncingBackground=false;}
 }
 void EnsureBackgroundOrder(){
  if(closing||!registered||!IsHandleCreated||background.IsDisposed||!background.IsHandleCreated||!background.Visible)return;
  // A first show or later window-position change can raise the solid tint over the icons.
  bool wasSyncing=syncingBackground;syncingBackground=true;
  try{if(Native.GetWindow(Handle,2)!=background.Handle){
   // SWP_NOOWNERZORDER also preserves WinForms' hidden owner for ShowInTaskbar=false.
   Native.SetWindowPos(background.Handle,Handle,0,0,0,0,0x213);
  }}
  finally{syncingBackground=wasSyncing;}
 }
 readonly Session session=new Session();
 readonly FlowLayoutPanel windowList=new FlowLayoutPanel();
 readonly Panel commandPanel=new Panel(),endPanel=new Panel();
 readonly Button apps=new LauncherButton(),restore=new Button();
 readonly Button quickSettings=new QuickSettingsButton();
 readonly Button coinCounter=new Button();
 readonly Label clock=new Label();readonly BatteryMeter battery=new BatteryMeter();ContextMenuStrip activeMenu;
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 readonly CompactTip tips=new CompactTip();
 readonly Dictionary<IntPtr,WindowButton> windowButtons=new Dictionary<IntPtr,WindowButton>();
 readonly Dictionary<PinnedApp,WindowButton> pinButtons=new Dictionary<PinnedApp,WindowButton>();
 readonly Dictionary<AppGroup,GroupButton> groupButtons=new Dictionary<AppGroup,GroupButton>();
 // RensGroups: one button per program that has 2+ loose windows, and the windows behind any button.
 readonly Dictionary<string,WindowButton> stackButtons=new Dictionary<string,WindowButton>();
 readonly Dictionary<Control,List<IntPtr>> windowsBehind=new Dictionary<Control,List<IntPtr>>();
 readonly uint callback=Native.RegisterWindowMessage("TaskbarCompass.Appbar.Callback"),shellRestart=Native.RegisterWindowMessage("TaskbarCreated");
 int refreshCount; Edge edge=Edge.Left;bool registered,placing,closing,ready;float dpiScale=1;IntPtr lastActive;
 readonly PetWallet pets=new PetWallet();readonly Stopwatch petTime=new Stopwatch();double petSaveSeconds;string petSaveError;DateTime bertFedUntil=DateTime.MinValue;
 BertReaction bertReaction;PetShop petShop;QuickSitesEditor quickSitesEditor;SearchWindow searchWindow;GroupEditor groupEditor;AppGroup editingGroup;
 public string Failure;
 public bool Ready{get{return ready;}}public Edge CurrentEdge{get{return edge;}}
 Button ButtonAt(Point screen){
  if(closing||!Enabled)return null;
  foreach(Button button in new[]{apps,restore,quickSettings,coinCounter})if(button.Visible&&button.Enabled&&button.RectangleToScreen(button.ClientRectangle).Contains(screen))return button;
  if(battery.Visible&&battery.RectangleToScreen(battery.ClientRectangle).Contains(screen))return quickSettings;
  if(!windowList.RectangleToScreen(windowList.ClientRectangle).Contains(screen))return null;
  return windowList.Controls.OfType<WindowButton>().FirstOrDefault(b=>b.Visible&&b.Enabled&&b.RectangleToScreen(b.ClientRectangle).Contains(screen));
 }
 public Bar(){Icon=AppIdentity.Icon;Preferences.Load();Opacity=1;
  pets.Load();
  Button pressed=null;
  background.MouseDown+=delegate(object sender,MouseEventArgs e){pressed=ButtonAt(background.PointToScreen(e.Location));};
  background.MouseUp+=delegate(object sender,MouseEventArgs e){
   Point screen=background.PointToScreen(e.Location);Button b=ButtonAt(screen);bool clicked=b!=null&&b==pressed;pressed=null;
   if(clicked){if(e.Button==MouseButtons.Left)b.PerformClick();else if(e.Button==MouseButtons.Right&&b.ContextMenuStrip!=null)b.ContextMenuStrip.Show(screen);}
  };
  background.MouseMove+=delegate(object sender,MouseEventArgs e){Button b=ButtonAt(background.PointToScreen(e.Location));string tip=b==null?"":tips.GetToolTip(b);if(tips.GetToolTip(background)!=tip)tips.SetToolTip(background,tip);};
  Text="Taskbar Compass - Replacement";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=true;TopMost=true;
  AutoScaleMode=AutoScaleMode.None;BackColor=Color.FromArgb(28,30,36);ForeColor=Color.FromArgb(234,242,248);
  TransparencyKey=BackColor;
  Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.Manual;
  foreach(Button b in new[]{apps,restore,quickSettings,coinCounter}){
   b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=Color.FromArgb(32,35,42);b.ForeColor=ForeColor;b.TabStop=true;
  }
  apps.Text="";apps.AccessibleName="Apps and taskbar settings";
  // 🚪 rens-groups, 2026-12-02: Ren asked for "an exit button on the taskbar itself". This button
  // always was the exit (it puts the Windows taskbar back and closes Compass), but it said
  // "Restore", which does not look like a way out. Same button, same action, honest label.
  restore.Text="✕ Exit";restore.AccessibleName="Exit Taskbar Compass and bring back the Windows taskbar";restore.BackColor=Color.FromArgb(43,48,56);
  apps.Click+=delegate{LaunchMenu();};restore.Click+=delegate{Close();};
  quickSettings.AccessibleName="Open Windows quick settings - Wi-Fi, sound and battery";
  quickSettings.Click+=delegate{try{WindowsQuickSettings.Open();}catch(Exception ex){PopupMessage.Show(this,ex.Message,"Quick settings");}};
  battery.Cursor=Cursors.Hand;battery.Click+=delegate{quickSettings.PerformClick();};
  tips.SetToolTip(quickSettings,"Open Windows quick settings (Windows + A)");tips.SetToolTip(battery,"Battery status - click for Windows quick settings");
  endPanel.Controls.Add(quickSettings);
  coinCounter.ForeColor=Color.FromArgb(255,217,110);coinCounter.Font=new Font("Segoe UI Semibold",8.5f);coinCounter.AutoEllipsis=true;coinCounter.Cursor=Cursors.Hand;coinCounter.Click+=delegate{OpenPetShop();};endPanel.Controls.Add(coinCounter);
  commandPanel.Controls.Add(apps);endPanel.Controls.Add(restore);endPanel.Controls.Add(clock);endPanel.Controls.Add(battery);
  clock.TextAlign=ContentAlignment.MiddleCenter;UpdateClock();
  tips.SetToolTip(clock,pets.CurrentName+" - your taskbar pet");
  windowList.AutoScroll=true;windowList.WrapContents=false;windowList.BackColor=BackColor;
  Controls.Add(windowList);Controls.Add(commandPanel);Controls.Add(endPanel);
  tips.SetToolTip(restore,"Restore Windows taskbar and its previous auto-hide setting, then exit.");
  tips.SetToolTip(apps,"Search, launch apps, and adjust taskbar settings.");
  timer.Interval=150;timer.Tick+=delegate{if(!session.Tick()){Close();return;}EnsureBackgroundOrder();EarnPetCoins();if(++refreshCount%5==0){UpdateWindows();battery.UpdateReading();}UpdateClock();};
  Shown+=delegate{Initialize();};FormClosing+=delegate(object sender,FormClosingEventArgs e){DiagnosticLog.Write("Bar closing: "+e.CloseReason);Cleanup();};
 }
 void UpdateClock(){
  coinCounter.Text=CoinText(pets.Coins)+" coins";coinCounter.AccessibleName=pets.Coins.ToString("0.00")+" coins - open Pet Shop";
  string coinTip=petSaveError??("Your coins: "+pets.Coins.ToString("0.00")+". Click to open Pet Shop.");if(tips.GetToolTip(coinCounter)!=coinTip)tips.SetToolTip(coinCounter,coinTip);
  DateTime now=DateTime.Now;
  clock.ForeColor=(now.Hour>=22||now.Hour<6)?Color.FromArgb(255,45,45):Color.FromArgb(80,195,255);
  clock.Text=(now<bertFedUntil?pets.Current.Emoji+" "+pets.Current.Food:"\u23F0 "+pets.Current.Emoji)+(edge==Edge.Left||edge==Edge.Right?"\n":" ")+now.ToString("h:mmtt",System.Globalization.CultureInfo.InvariantCulture).ToLowerInvariant();
 }
 public static string CoinText(decimal value){return value>=1000000m?(Decimal.Floor(value/100000m)/10m).ToString("0.#")+"m":value>=1000m?(Decimal.Floor(value/100m)/10m).ToString("0.#")+"k":(Decimal.Floor(value*10m)/10m).ToString("0.0");}
 void OpenSearchWindow(){if(closing)return;if(searchWindow!=null&&!searchWindow.IsDisposed){searchWindow.Activate();return;}SearchWindow search=new SearchWindow{TopMost=true};searchWindow=search;search.FormClosed+=delegate{if(searchWindow==search)searchWindow=null;if(closing||search.DialogResult!=DialogResult.OK||search.Selected==null)return;SearchEntry entry=search.Selected;if(entry.Window!=IntPtr.Zero){if(Native.IsWindow(entry.Window)){Native.Activate(entry.Window);lastActive=entry.Window;}else PopupMessage.Show(this,"That window has closed. Search again.","Taskbar Compass");}else Launch(entry.File);};search.Show();search.Activate();}
 void OpenQuickSitesEditor(){if(closing)return;if(quickSitesEditor!=null&&!quickSitesEditor.IsDisposed){quickSitesEditor.Activate();return;}QuickSitesEditor editor=new QuickSitesEditor{TopMost=true,StartPosition=FormStartPosition.CenterScreen};quickSitesEditor=editor;editor.FormClosed+=delegate{if(quickSitesEditor==editor)quickSitesEditor=null;};editor.Show();editor.Activate();}
 void OpenPetShop(){
  if(closing)return;
  if(petShop!=null&&!petShop.IsDisposed){petShop.Activate();return;}
  PetShop shop=new PetShop(pets,delegate{bertFedUntil=DateTime.MinValue;if(bertReaction!=null)bertReaction.Dispose();tips.SetToolTip(clock,pets.CurrentName+" - your taskbar pet");UpdateClock();});
  petShop=shop;shop.StartPosition=FormStartPosition.CenterScreen;shop.TopMost=true;
  shop.FormClosed+=delegate{if(petShop==shop)petShop=null;if(!closing)UpdateClock();};
  // The appbar deliberately rejects activation; give the shop an independent input window.
  shop.Show();shop.Activate();
 }
 void EarnPetCoins(){double seconds=petTime.Elapsed.TotalSeconds;petTime.Restart();pets.Earn(seconds,IdleTime.IsIdle());petSaveSeconds+=Math.Min(seconds,5);if(petSaveSeconds>=5){SavePetProgress();}}
 void FeedBert(){
  try{pets.Feed();}catch(Exception ex){PopupMessage.Show(this,"Couldn't save the snack count.\n"+ex.Message,"Your pet");return;}
  bertFedUntil=DateTime.Now.AddSeconds(6);UpdateClock();Pet pet=pets.Current;
  string message=pets.CurrentName+": "+pet.Reaction+"\nSnacks enjoyed: "+pets.Snacks[pets.Equipped];
  BeginInvoke((Action)delegate{if(closing)return;if(bertReaction!=null)bertReaction.Dispose();bertReaction=new BertReaction(message,pet.Emoji+" "+pet.Food);bertReaction.ShowBeside(clock,edge);});
 }
 void SavePetProgress(){try{pets.Save();petSaveSeconds=0;petSaveError=null;}catch(Exception ex){petSaveSeconds=0;petSaveError="Coin saving failed: "+ex.Message;tips.SetToolTip(coinCounter,petSaveError);}}
 void SaveForSessionMessage(int message,IntPtr ending){if(ready&&(message==0x11||(message==0x16&&ending!=IntPtr.Zero)))SavePetProgress();}
 protected override bool ShowWithoutActivation{get{return true;}}
 void Initialize(){
  try{
   using(Graphics g=CreateGraphics())dpiScale=g.DpiX/96f;
   session.Begin(Handle);Native.ABD d=Native.Data(Handle);d.Callback=callback;
   if(Native.SHAppBarMessage(0,ref d)==UIntPtr.Zero)throw new Exception("Windows could not register the replacement taskbar.");
   registered=true;
   string config=Path.Combine(RecoveryRecord.Folder,"edge.txt");Edge saved;
   if(File.Exists(config)&&Enum.TryParse<Edge>(File.ReadAllText(config),out saved)&&Enum.IsDefined(typeof(Edge),saved))edge=saved;
   DockEdge(edge);UpdateWindows();battery.UpdateReading();UpdateClock();
   if(!Native.RegisterHotKey(Handle,1,0x4000|1|2|4,0x52))tips.SetToolTip(restore,"Use this button to restore. Ctrl+Alt+Shift+R is already in use.");
   moveCallback=delegate(IntPtr hook,uint kind,IntPtr window,int obj,int child,uint thread,uint time){if(!closing&&ready)BeginInvoke((Action)delegate{KeepDraggedWindowClear(window);});};
   moveHook=Native.SetWinEventHook(0xB,0xB,IntPtr.Zero,moveCallback,0,0,2);
   if(moveHook==IntPtr.Zero)throw new Exception("Windows could not enable taskbar edge protection.");
   petTime.Restart();timer.Start();ready=true;
   DaydiceIntegration.AttachRewards(pets,delegate{return ready&&registered&&!closing;},UpdateClock);
  }catch(Exception ex){Failure=ex.Message;Cleanup();PopupMessage.Show("The replacement could not start. Windows taskbar restoration was attempted.\n\n"+ex.Message,"Taskbar Compass");Close();}
 }
 public void DockEdge(Edge next){
  if(!registered||placing||closing)return;placing=true;
  try{
   if(edge!=next){
 Native.RemoveBar(Handle);
 Native.ABD registration=Native.Data(Handle);registration.Callback=callback;
 if(Native.SHAppBarMessage(0,ref registration)==UIntPtr.Zero)throw new Exception("Could not register the new taskbar edge.");
}
edge=next;Rectangle bounds=Native.Monitor(false);bool vertical=edge==Edge.Left||edge==Edge.Right;
   int thickness=(int)Math.Round((vertical?74:54)*dpiScale);
   Native.ABD d=Native.Data(Handle);d.Edge=(uint)edge;d.Rect=new Native.RECT(bounds);
   if(edge==Edge.Left)d.Rect.R=d.Rect.L+thickness;if(edge==Edge.Right)d.Rect.L=d.Rect.R-thickness;
   if(edge==Edge.Top)d.Rect.B=d.Rect.T+thickness;if(edge==Edge.Bottom)d.Rect.T=d.Rect.B-thickness;
   Native.SHAppBarMessage(2,ref d);
   if(edge==Edge.Left)d.Rect.R=d.Rect.L+thickness;if(edge==Edge.Right)d.Rect.L=d.Rect.R-thickness;
   if(edge==Edge.Top)d.Rect.B=d.Rect.T+thickness;if(edge==Edge.Bottom)d.Rect.T=d.Rect.B-thickness;
   Native.SHAppBarMessage(3,ref d);
   if(!hasDock||dockedAt!=d.Rect.Rectangle)DiagnosticLog.Write("Docked: Windows gave the bar "+d.Rect.Rectangle+" on a screen of "+bounds);   // once per new place, not once per re-dock
   dockedAt=d.Rect.Rectangle;hasDock=true;Bounds=dockedAt;LayoutBar(vertical);
   try{File.WriteAllText(Path.Combine(RecoveryRecord.Folder,"edge.txt"),edge.ToString());}catch{}
  }finally{placing=false;}
 }
 int D(int v){return (int)Math.Round(v*dpiScale);}
 void LayoutBar(bool vertical){
 SuspendLayout();
 if(vertical){
  commandPanel.SetBounds(0,0,Width,D(56));endPanel.SetBounds(0,Height-D(226),Width,D(226));
  apps.SetBounds(D(12),D(6),D(50),D(44));
  clock.SetBounds(0,0,Width,D(38));coinCounter.SetBounds(D(3),D(40),Width-D(6),D(26));quickSettings.SetBounds(D(5),D(70),Width-D(10),D(36));battery.SetBounds(D(2),D(109),Width-D(4),D(60));battery.Vertical=true;restore.SetBounds(D(7),D(183),Width-D(14),D(32));
  windowList.SetBounds(D(8),D(56),Width-D(8),Math.Max(D(50),Height-D(287)));windowList.FlowDirection=FlowDirection.TopDown;
 }else{
  commandPanel.SetBounds(0,0,D(60),Height);endPanel.SetBounds(Width-D(475),0,D(475),Height);
  apps.SetBounds(D(6),D(4),D(48),D(44));
  restore.SetBounds(D(8),D(10),D(70),D(34));quickSettings.SetBounds(D(84),D(9),D(64),D(36));battery.SetBounds(D(154),D(2),D(94),D(50));battery.Vertical=false;coinCounter.SetBounds(D(252),D(10),D(88),D(34));clock.SetBounds(D(344),D(6),D(129),D(42));
  windowList.SetBounds(D(64),D(2),Math.Max(D(70),Width-D(544)),Height-D(3));windowList.FlowDirection=FlowDirection.LeftToRight;
 }
 foreach(WindowButton b in windowButtons.Values.Concat(pinButtons.Values).Concat(stackButtons.Values)){b.Size=new Size(D(48),D(44));b.Vertical=vertical;b.Invalidate();}
 foreach(GroupButton b in groupButtons.Values){b.Size=new Size(D(48),D(44));b.Vertical=vertical;}
 AlignApps();ResumeLayout();SyncBackground();
}public void UpdateWindows(){
  if(closing)return;List<IntPtr>handles=Native.Windows(Process.GetCurrentProcess().Id);
  IntPtr fg=Native.GetForegroundWindow();if(handles.Contains(fg))lastActive=fg;
  List<PinnedApp> visiblePins=Preferences.Pins.Where(p=>!Preferences.Grouped(p)).ToList();
  foreach(PinnedApp removed in pinButtons.Keys.Except(visiblePins).ToArray()){WindowButton b=pinButtons[removed];windowList.Controls.Remove(b);pinButtons.Remove(removed);b.Dispose();}
  Dictionary<IntPtr,string> paths=handles.ToDictionary(h=>h,h=>PinnedApp.WindowPath(h));
  int pinIndex=0;
  foreach(AppGroup removed in groupButtons.Keys.Except(Preferences.Groups).ToArray()){Button b=groupButtons[removed];windowList.Controls.Remove(b);groupButtons.Remove(removed);b.Dispose();}
  foreach(AppGroup group in Preferences.Groups){
   GroupButton b;if(!groupButtons.TryGetValue(group,out b)){
    b=new GroupButton();
    AppGroup item=group;Button owner=b;b.Click+=delegate{GroupMenu(item,owner);};
    ContextMenuStrip edit=new DarkMenu();edit.Items.Add("Edit group...",null,delegate{QueueGroupEditor(item);});edit.Items.Add("Ungroup apps",null,delegate{QueueUngroup(item);});b.ContextMenuStrip=edit;b.Disposed+=delegate{edit.Dispose();};
    groupButtons.Add(group,b);windowList.Controls.Add(b);
   }
   List<IntPtr> grouped=handles.Where(h=>group.Apps.Any(a=>!String.IsNullOrEmpty(a.Target)&&String.Equals(paths[h],a.Target,StringComparison.OrdinalIgnoreCase))).ToList();
   b.SetGroup(group);b.Text="";b.AccessibleName="Open group "+group.Name;b.Size=new Size(D(48),D(44));b.Vertical=edge==Edge.Left||edge==Edge.Right;
   b.Target=grouped.FirstOrDefault();b.Active=grouped.Contains(lastActive);b.Count=grouped.Count;b.Invalidate();
   tips.SetToolTip(b,group.Name+" - "+group.Apps.Count+" apps"+(grouped.Count>0?", "+grouped.Count+" open":"")+(group.IconStyle!=0?"; custom icon":group.IconApp==null?"":"; logo: "+group.IconApp.Name));windowList.Controls.SetChildIndex(b,pinIndex++);
   handles.RemoveAll(h=>grouped.Contains(h));
  }
  foreach(PinnedApp pin in visiblePins){
   WindowButton b;
   if(!pinButtons.TryGetValue(pin,out b)){
    b=new WindowButton(IntPtr.Zero);Bitmap pinIcon=pin.GetIcon();Bitmap oldIcon=b.AppIcon;b.AppIcon=pinIcon;oldIcon.Dispose();WindowButton button=b;PinnedApp item=pin;
    b.Click+=delegate{List<IntPtr> behind;if(button.Target==IntPtr.Zero)Launch(item.Path);else if(windowsBehind.TryGetValue(button,out behind)&&behind.Count>1)StackMenu(item.Name,behind,button);else if(Native.GetForegroundWindow()==button.Target){Native.ShowWindow(button.Target,6);lastActive=IntPtr.Zero;}else{Native.Activate(button.Target);lastActive=button.Target;}};
    ContextMenuStrip menu=new DarkMenu();menu.Items.Add("Open new instance",null,delegate{Launch(item.Path);});
    menu.Items.Add("Unpin from Taskbar Compass",null,delegate{Preferences.Pins.Remove(item);Preferences.SavePins();BeginInvoke((Action)UpdateWindows);});
    b.ContextMenuStrip=menu;b.Disposed+=delegate{menu.Dispose();windowsBehind.Remove(button);};pinButtons.Add(pin,b);windowList.Controls.Add(b);
   }
   // RensGroups: with stacking on, a pin stands for every window of its program (and shows the
   // count); with it off, it takes the first window only, exactly as the original code did.
   List<IntPtr> mine=handles.Where(h=>!String.IsNullOrEmpty(pin.Target)&&String.Equals(paths[h],pin.Target,StringComparison.OrdinalIgnoreCase)).ToList();
   if(Preferences.StackWindows){b.Target=mine.Contains(lastActive)?lastActive:mine.FirstOrDefault();b.Count=mine.Count;windowsBehind[b]=mine;handles.RemoveAll(h=>mine.Contains(h));}
   else{b.Target=mine.FirstOrDefault();b.Count=0;windowsBehind.Remove(b);if(b.Target!=IntPtr.Zero)handles.Remove(b.Target);}
   b.Active=b.Target!=IntPtr.Zero&&b.Target==lastActive&&!Native.IsIconic(b.Target);
   b.AccessibleName=(b.Target==IntPtr.Zero?"Launch ":"Switch to ")+pin.Name;
   tips.SetToolTip(b,pin.Name+(b.Target==IntPtr.Zero?" (pinned)":b.Count>1?" - "+b.Count+" windows":" - "+Native.Title(b.Target)));
   b.Size=new Size(D(48),D(44));b.Vertical=edge==Edge.Left||edge==Edge.Right;b.Invalidate();windowList.Controls.SetChildIndex(b,pinIndex++);
  }
  // RensGroups: STACKS. Whatever is left (not in a group, not pinned) is sorted by program. A program
  // with two or more windows gets ONE button with a count; click it for the list of windows.
  List<KeyValuePair<string,List<IntPtr>>> stacks=Preferences.StackWindows?RensGroups.Stacks(handles,h=>RensGroups.Key(h,paths[h])):new List<KeyValuePair<string,List<IntPtr>>>();
  foreach(string gone in stackButtons.Keys.Except(stacks.Select(s=>s.Key)).ToArray()){WindowButton old=stackButtons[gone];windowList.Controls.Remove(old);stackButtons.Remove(gone);old.Dispose();}
  foreach(KeyValuePair<string,List<IntPtr>> stack in stacks){
   WindowButton b;string key=stack.Key;string label=RensGroups.StackName(key);
   if(!stackButtons.TryGetValue(key,out b)){
    b=new WindowButton(stack.Value[0]);WindowButton button=b;
    b.Click+=delegate{List<IntPtr> behind;if(windowsBehind.TryGetValue(button,out behind))StackMenu(label,behind,button);};
    ContextMenuStrip menu=new DarkMenu();
    menu.Items.Add("Close all of these windows",null,delegate{List<IntPtr> behind;if(windowsBehind.TryGetValue(button,out behind))foreach(IntPtr w in behind.ToArray())Native.PostMessage(w,0x10,IntPtr.Zero,IntPtr.Zero);});
    string executable=PinnedApp.WindowPath(stack.Value[0]);
    if(!String.IsNullOrEmpty(executable))menu.Items.Add("Pin to Taskbar Compass",null,delegate{Preferences.Add(executable);Preferences.SavePins();BeginInvoke((Action)UpdateWindows);});
    b.ContextMenuStrip=menu;b.Disposed+=delegate{menu.Dispose();windowsBehind.Remove(button);};stackButtons.Add(key,b);windowList.Controls.Add(b);
   }
   windowsBehind[b]=stack.Value;b.Count=stack.Value.Count;b.Target=stack.Value.Contains(lastActive)?lastActive:stack.Value[0];
   b.Active=stack.Value.Contains(lastActive)&&!Native.IsIconic(lastActive);b.Text="";b.AccessibleName=label+", "+stack.Value.Count+" windows";tips.SetToolTip(b,label+" - "+stack.Value.Count+" windows");
   b.Size=new Size(D(48),D(44));b.Vertical=edge==Edge.Left||edge==Edge.Right;b.Invalidate();
   handles.RemoveAll(h=>stack.Value.Contains(h));
  }
  foreach(IntPtr h in windowButtons.Keys.Except(handles).ToArray()){
   WindowButton old=windowButtons[h];windowList.Controls.Remove(old);windowButtons.Remove(h);old.Dispose();
  }
  foreach(IntPtr h in handles){
   WindowButton b;if(!windowButtons.TryGetValue(h,out b)){
    b=new WindowButton(h);IntPtr target=h;
    b.Click+=delegate{
     if(Native.GetForegroundWindow()==target){Native.ShowWindow(target,6);lastActive=IntPtr.Zero;}
     else{Native.Activate(target);lastActive=target;}
    };
    ContextMenuStrip menu=new DarkMenu();
    menu.Items.Add("Activate window",null,delegate{Native.Activate(target);lastActive=target;});
    menu.Items.Add("Close window",null,delegate{Native.PostMessage(target,0x10,IntPtr.Zero,IntPtr.Zero);});
    string executable=PinnedApp.WindowPath(target);
    if(!String.IsNullOrEmpty(executable))menu.Items.Add("Pin to Taskbar Compass",null,delegate{Preferences.Add(executable);Preferences.SavePins();BeginInvoke((Action)UpdateWindows);});
    b.ContextMenuStrip=menu;b.Disposed+=delegate{menu.Dispose();};windowButtons.Add(h,b);windowList.Controls.Add(b);
   }
   string title=Native.Title(h);b.Text="";b.AccessibleName="Switch to "+title;tips.SetToolTip(b,title);
   b.Active=h==lastActive&&!Native.IsIconic(h);b.Invalidate();
   bool vertical=edge==Edge.Left||edge==Edge.Right;b.Size=new Size(D(48),D(44));b.Vertical=vertical;
  }
  AlignApps();
 }
 void AlignApps(){
  bool vertical=edge==Edge.Left||edge==Edge.Right;
  int used=windowList.Controls.Cast<Control>().Sum(c=>vertical?c.Height+c.Margin.Vertical:c.Width+c.Margin.Horizontal);
  int available=vertical?windowList.ClientSize.Height:windowList.ClientSize.Width;
  int gap=Preferences.AppsAtEnd?Math.Max(0,available-used):0;
  Padding padding=vertical?new Padding(0,gap,0,0):new Padding(gap,0,0,0);
  if(windowList.Padding!=padding){windowList.AutoScrollPosition=Point.Empty;windowList.Padding=padding;}
 }
 void Launch(string file){
  try{ProcessStartInfo start=file.StartsWith("shell:AppsFolder\\",StringComparison.OrdinalIgnoreCase)?new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\""+file.Replace("\"","")+"\""):new ProcessStartInfo(file);start.UseShellExecute=true;Process.Start(start);}catch(Exception ex){PopupMessage.Show(this,"Could not open "+file+"\n"+ex.Message,"Taskbar Compass");}
 }
 void EditGroup(AppGroup group){
  if(activeMenu!=null)activeMenu.Close();
  if(closing)return;
  if(groupEditor!=null&&!groupEditor.IsDisposed){groupEditor.Activate();return;}
  GroupEditor editor=new GroupEditor(group){TopMost=true};groupEditor=editor;editingGroup=group;
  editor.FormClosed+=delegate{
   if(groupEditor==editor){groupEditor=null;editingGroup=null;}
   if(closing||editor.DialogResult!=DialogResult.OK)return;
   if(editor.UngroupRequested){Ungroup(group);return;}
   if(group!=null){editor.Result.LastSelected=group.LastSelected;foreach(PinnedApp app in group.Apps)Preferences.Add(app.Path);int index=Preferences.Groups.IndexOf(group);Preferences.Groups[index]=editor.Result;}
   else Preferences.Groups.Add(editor.Result);
   Preferences.SaveGroups();Preferences.SavePins();BeginInvoke((Action)UpdateWindows);
  };
  editor.Show();editor.Activate();
 }
 void RememberGroupApp(AppGroup group,PinnedApp app){group.LastSelected=app.Path;Preferences.SaveGroups();GroupButton b;if(groupButtons.TryGetValue(group,out b))b.SetGroup(group);}
 void GroupMenu(AppGroup group,Control owner){
  ContextMenuStrip menu=new DarkMenu();menu.ImageScalingSize=new Size(24,24);menu.Items.Add(new ToolStripMenuItem(group.Name+"  ·  "+group.Apps.Count+" apps"){Enabled=false});menu.Items.Add(new ToolStripSeparator());
  List<IntPtr> windows=Native.Windows(Process.GetCurrentProcess().Id);Dictionary<IntPtr,string> paths=windows.ToDictionary(h=>h,h=>PinnedApp.WindowPath(h));
  foreach(PinnedApp app in group.Apps){
   PinnedApp target=app;Bitmap icon=app.GetIcon();menu.Disposed+=delegate{icon.Dispose();};
   List<IntPtr> matches=windows.Where(h=>!String.IsNullOrEmpty(app.Target)&&String.Equals(paths[h],app.Target,StringComparison.OrdinalIgnoreCase)).ToList();
   ToolStripMenuItem item=new ToolStripMenuItem(RensGroups.OpenLabel(app.Name,matches.Count),icon);menu.Items.Add(item);
   if(matches.Count==0)item.Click+=delegate{RememberGroupApp(group,target);Launch(target.Path);};
   else if(matches.Count==1){IntPtr only=matches[0];item.Click+=delegate{RememberGroupApp(group,target);Native.Activate(only);lastActive=only;};}   // RensGroups: one window open, so one click goes to it
   else{foreach(IntPtr h in matches){IntPtr window=h;item.DropDownItems.Add(Native.Title(h),null,delegate{RememberGroupApp(group,target);Native.Activate(window);lastActive=window;});}item.DropDownItems.Add("Open new instance",null,delegate{RememberGroupApp(group,target);Launch(target.Path);});}
  }
  if(group.Apps.Count==0)menu.Items.Add(new ToolStripMenuItem("No apps yet - choose Edit group"){Enabled=false});
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Edit group...",null,delegate{QueueGroupEditor(group);});
  menu.Items.Add("Ungroup apps",null,delegate{QueueUngroup(group);});
  ShowMenu(menu,owner);
 }
 void ShowMenu(ContextMenuStrip m,Control owner){
  DarkMenu.Style(m);if(activeMenu!=null)activeMenu.Dispose();activeMenu=m;
  Size size=m.GetPreferredSize(Size.Empty);Rectangle anchor=owner.RectangleToScreen(owner.ClientRectangle);
  Point location=MenuLocation(Bounds,anchor,size,Screen.FromControl(this).WorkingArea,edge);
  m.Show(location);
 }
 public static Point MenuLocation(Rectangle bar,Rectangle anchor,Size size,Rectangle work,Edge edge){
  const int gap=4;
  int x=edge==Edge.Left?bar.Right+gap:edge==Edge.Right?bar.Left-size.Width-gap:anchor.Left;
  int y=edge==Edge.Top?bar.Bottom+gap:edge==Edge.Bottom?bar.Top-size.Height-gap:anchor.Top;
  return new Point(Math.Max(work.Left,Math.Min(x,work.Right-size.Width)),Math.Max(work.Top,Math.Min(y,work.Bottom-size.Height)));
 }
 // RensGroups: the list of windows behind a stack (or a pinned app with several windows open).
 void StackMenu(string name,List<IntPtr> windows,Control owner){
  ContextMenuStrip menu=new DarkMenu();menu.ImageScalingSize=new Size(24,24);
  List<IntPtr> live=windows.Where(w=>Native.IsWindow(w)).ToList();
  menu.Items.Add(new ToolStripMenuItem(name+"  ·  "+live.Count+" windows"){Enabled=false});menu.Items.Add(new ToolStripSeparator());
  foreach(IntPtr w in live){IntPtr window=w;Bitmap icon=Native.WindowIcon(w);if(icon!=null)menu.Disposed+=delegate{icon.Dispose();};
   ToolStripMenuItem item=new ToolStripMenuItem(RensGroups.Short(Native.Title(w),70),icon);if(w==lastActive)item.Font=new Font(menu.Font,FontStyle.Bold);
   item.Click+=delegate{Native.Activate(window);lastActive=window;};menu.Items.Add(item);}
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Close all "+live.Count+" windows",null,delegate{foreach(IntPtr w in live)Native.PostMessage(w,0x10,IntPtr.Zero,IntPtr.Zero);});
  ShowMenu(menu,owner);
 }
 void QueueGroupEditor(AppGroup group){if(activeMenu!=null)activeMenu.Close();BeginInvoke((Action)delegate{if(!closing)EditGroup(group);});}
 void QueueUngroup(AppGroup group){if(activeMenu!=null)activeMenu.Close();BeginInvoke((Action)delegate{if(!closing)Ungroup(group);});}
 void Ungroup(AppGroup group){
  if(group==null||!Preferences.Groups.Contains(group))return;
  if(editingGroup==group&&groupEditor!=null){groupEditor.Dispose();groupEditor=null;editingGroup=null;}
  foreach(PinnedApp app in group.Apps)Preferences.Add(app.Path);
  Preferences.Groups.Remove(group);Preferences.SaveGroups();Preferences.SavePins();BeginInvoke((Action)UpdateWindows);
 }
 void LaunchMenu(){
  ContextMenuStrip m=new DarkMenu();
  m.Items.Add(new ToolStripMenuItem("TASKBAR COMPASS"){Enabled=false});
  m.Items.Add(SettingsMenu());
  m.Items.Add("Open taskbar setup...",null,delegate{IntPtr setup=Native.FindWindow(null,SetupWindow.Caption);if(setup!=IntPtr.Zero)Native.PostMessage(setup,SetupWindow.ShowMessage,IntPtr.Zero,IntPtr.Zero);});
  m.Items.Add("Feed "+pets.CurrentName+" "+pets.Current.Food,null,delegate{FeedBert();});
  m.Items.Add("Pet Shop \U0001FA99",null,delegate{OpenPetShop();});
  m.Items.Add("Daydice reminders...",null,delegate{if(activeMenu!=null)activeMenu.Close();BeginInvoke((Action)DaydiceIntegration.Open);});
  m.Items.Add("Project attribution...",null,delegate{MessageBox.Show(this,ProjectOrigin.Notice,"Project attribution");});
  m.Items.Add("Search apps...",null,delegate{if(activeMenu!=null)activeMenu.Close();BeginInvoke((Action)OpenSearchWindow);});
  m.Items.Add(new ToolStripSeparator());QuickSites.AddTo(m.Items,Launch);
  m.Items.Add("Edit quick websites...",null,delegate{if(activeMenu!=null)activeMenu.Close();BeginInvoke((Action)OpenQuickSitesEditor);});
  m.Items.Add(new ToolStripSeparator());
  m.Items.Add("Create app group...",null,delegate{QueueGroupEditor(null);});
  // RensGroups: the on/off switch for stacking.
  ToolStripMenuItem stacking=new ToolStripMenuItem("Stack windows of the same app"){Checked=Preferences.StackWindows};
  stacking.Click+=delegate{Preferences.StackWindows=!Preferences.StackWindows;Preferences.SaveStacking();BeginInvoke((Action)UpdateWindows);};m.Items.Add(stacking);
  m.Items.Add("Pin an app...",null,delegate{using(OpenFileDialog d=new OpenFileDialog{Title="Pin a program or shortcut",Filter="Programs and shortcuts|*.exe;*.lnk",DereferenceLinks=false})if(d.ShowDialog(this)==DialogResult.OK){Preferences.Add(d.FileName);Preferences.SavePins();UpdateWindows();}});
  m.Items.Add("Installed apps",null,delegate{Launch("shell:AppsFolder");});
  m.Items.Add("File Explorer",null,delegate{Launch("explorer.exe");});
  m.Items.Add("Notepad",null,delegate{Launch("notepad.exe");});
  m.Items.Add("Windows Settings",null,delegate{Launch("ms-settings:");});
  m.Items.Add("Choose a program...",null,delegate{
   using(OpenFileDialog d=new OpenFileDialog{Title="Launch a program or shortcut",Filter="Programs and shortcuts|*.exe;*.lnk|All files|*.*"})
    if(d.ShowDialog(this)==DialogResult.OK)Launch(d.FileName);
  });
  m.Items.Add(new ToolStripSeparator());
  m.Items.Add("About this replacement",null,delegate{
   PopupMessage.Show(this,"Taskbar Compass "+Application.ProductVersion+" - a real replacement taskbar\n\n"+
    "Click a running window to activate or minimize it. Right-click for window actions. Apps launches programs. Taskbar settings in this menu moves the bar to any screen edge.\n\n"+
    "Windows reserves room for this bar on the primary monitor. Native taskbars are temporarily hidden and auto-hide is temporarily enabled. Restore & exit returns their original visibility and auto-hide setting.\n\n"+
    "A separate watchdog restores Windows if this process exits unexpectedly. Ctrl+Alt+Shift+R also restores when available. Run RestoreWindowsTaskbar.exe for emergency recovery.\n\n"+
    "Pinned apps stay visible when closed. Taskbar settings includes alignment and transparency. This version has no native notification tray, notification badges, Start-menu clone, or separate bars on other monitors. It does not replace Explorer permanently.",
    "About Taskbar Compass",MessageBoxButtons.OK,MessageBoxIcon.Information);
  });
  m.Items.Add(new ToolStripSeparator());
  // ⚡ POWER LIVES BEHIND A DOOR (Ren, 2026-12-03). These two used to sit at the top level, where a
  //    single stray "r" could land on "Restart...". Tucked into a submenu, no keystroke at this level
  //    can reach them -- you have to open Power on purpose first.
  ToolStripMenuItem power=new ToolStripMenuItem("Power");
  power.DropDownItems.Add(new ToolStripMenuItem("POWER"){Enabled=false});
  power.DropDownItems.Add("Restart...",null,delegate{ConfirmPower(true);});
  power.DropDownItems.Add("Shut down...",null,delegate{ConfirmPower(false);});
  m.Items.Add(power);
  ShowMenu(m,apps);
 }
 void ConfirmPower(bool restart){
  string action=restart?"Restart":"Shut down";
  if(PopupMessage.Show(this,action+" this PC now? Save your work before continuing.",action+" computer",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  try{Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),restart?"/r /t 0":"/s /t 0"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});Close();}
  catch(Exception ex){PopupMessage.Show(this,"Could not "+action.ToLower()+" the PC.\n"+ex.Message,"Taskbar Compass");}
 }
 ToolStripMenuItem SettingsMenu(){
  ToolStripMenuItem m=new ToolStripMenuItem("Taskbar settings");
  m.DropDownItems.Add(new ToolStripMenuItem("TASKBAR SETTINGS"){Enabled=false});
  foreach(Edge e in Enum.GetValues(typeof(Edge))){Edge target=e;ToolStripMenuItem i=new ToolStripMenuItem(e.ToString()){Checked=e==edge};i.Click+=delegate{DockEdge(target);};m.DropDownItems.Add(i);}
  m.DropDownItems.Add(new ToolStripSeparator());ToolStripMenuItem alignment=new ToolStripMenuItem("App alignment");
  bool vertical=edge==Edge.Left||edge==Edge.Right;
  foreach(bool atEnd in new[]{false,true}){bool target=atEnd;ToolStripMenuItem i=new ToolStripMenuItem(vertical?(atEnd?"Bottom":"Top"):(atEnd?"Right":"Left")){Checked=Preferences.AppsAtEnd==atEnd};i.Click+=delegate{Preferences.SetAlignment(target);AlignApps();};alignment.DropDownItems.Add(i);}m.DropDownItems.Add(alignment);
  m.DropDownItems.Add(new ToolStripSeparator());ToolStripMenuItem transparency=new ToolStripMenuItem("Transparency");
  foreach(int value in new[]{100,85,65,50,35}){int opacity=value;ToolStripMenuItem i=new ToolStripMenuItem(value==100?"Off (solid)":(100-value)+"% transparent"){Checked=Preferences.OpacityPercent==value};i.Click+=delegate{Preferences.SetOpacity(opacity);SyncBackground();};transparency.DropDownItems.Add(i);}m.DropDownItems.Add(transparency);
  transparency.DropDownItems.Add(new ToolStripSeparator());
  ToolStripMenuItem tint=new ToolStripMenuItem("Colour tint");transparency.DropDownItems.Add(tint);
  string[] names={"Default (dark)","Blue","Purple","Pink","Red","Orange","Green","Teal"};
  Color[] colors={Preferences.DefaultTint,Color.FromArgb(35,95,210),Color.FromArgb(125,60,200),Color.FromArgb(210,65,145),Color.FromArgb(205,45,55),Color.FromArgb(225,120,35),Color.FromArgb(40,160,85),Color.FromArgb(25,155,165)};
  for(int n=0;n<names.Length;n++){Color color=colors[n];ToolStripMenuItem choice=new ToolStripMenuItem(names[n]){Checked=Preferences.BackgroundTint.ToArgb()==color.ToArgb()};choice.Click+=delegate{ApplyTint(color);};tint.DropDownItems.Add(choice);}
  tint.DropDownItems.Add(new ToolStripSeparator());
  tint.DropDownItems.Add("Custom colour...",null,delegate{using(ThemeColorPicker picker=new ThemeColorPicker{Color=Preferences.BackgroundTint,FullOpen=true,AnyColor=true})if(picker.ShowDialog(this)==DialogResult.OK)ApplyTint(picker.Color);});
  return m;
 }
 void ApplyTint(Color color){try{Preferences.SetTint(color);SyncBackground();}catch(Exception ex){PopupMessage.Show(this,"Couldn't save the background colour.\n"+ex.Message,"Taskbar Compass");}}
 void Cleanup(){
  DaydiceIntegration.DetachRewards(pets);
  if(bertReaction!=null){bertReaction.Dispose();bertReaction=null;}
  if(closing)return;closing=true;timer.Stop();if(searchWindow!=null){searchWindow.Dispose();searchWindow=null;}if(quickSitesEditor!=null){quickSitesEditor.Dispose();quickSitesEditor=null;}if(petShop!=null){petShop.Dispose();petShop=null;}if(groupEditor!=null){groupEditor.Dispose();groupEditor=null;editingGroup=null;}background.Dispose();Native.UnregisterHotKey(Handle,1);
  if(moveHook!=IntPtr.Zero){Native.UnhookWinEvent(moveHook);moveHook=IntPtr.Zero;}
  if(ready)SavePetProgress();
  if(registered){Native.RemoveBar(Handle);registered=false;}session.Dispose();
 }
 protected override void Dispose(bool d){if(d){Cleanup();timer.Dispose();tips.Dispose();if(activeMenu!=null)activeMenu.Dispose();}base.Dispose(d);}
 // 📌 rens-groups fix, 2026-12-02: THE BAR STAYS WHERE WINDOWS DOCKED IT.
 // Seen on Ren's screen and measured (work\rens-groups\where_is_the_bar.ps1): docked to the bottom,
 // the bar sat one bar-height too high (top 2024, bottom 2092 on a 2160 screen) with the strip
 // Windows keeps free for it (2092 to 2160) empty underneath. Windows hands the bar the right
 // place when asked; something moves the window afterwards.
 // So the bar now remembers the place Windows gave it (dockedAt). Every time anything is about to
 // move or resize the bar's window, Windows asks the window first ("window position changing").
 // Unless the bar itself is docking (placing) or shutting down, the answer is now: no, stay at
 // dockedAt. Each refused move is written to the diagnostics log with who asked, so the cause
 // can be read off Ren's PC instead of guessed.
 Rectangle dockedAt;bool hasDock;int refusedMoves;
 void HoldDockedPlace(ref Message m){
  if(!registered||placing||closing||!hasDock||m.LParam==IntPtr.Zero)return;
  int at=IntPtr.Size*2;                                   // WINDOWPOS: two handles, then x, y, width, height, flags
  int x=Marshal.ReadInt32(m.LParam,at),y=Marshal.ReadInt32(m.LParam,at+4),w=Marshal.ReadInt32(m.LParam,at+8),h=Marshal.ReadInt32(m.LParam,at+12);
  uint flags=(uint)Marshal.ReadInt32(m.LParam,at+16);
  bool moving=(flags&2)==0&&(x!=dockedAt.X||y!=dockedAt.Y);    // 2 = "position not changing"
  bool sizing=(flags&1)==0&&(w!=dockedAt.Width||h!=dockedAt.Height);   // 1 = "size not changing"
  if(!moving&&!sizing)return;
  if(refusedMoves++<12){
   string trace=new StackTrace().ToString();
   string who=trace.Contains("SetBoundsCore")||trace.Contains("set_Bounds")||trace.Contains("SetWindowPos")?"this program's own code":"Windows or another program";
   DiagnosticLog.Write("Refused a move of the docked bar: asked for x="+x+" y="+y+" w="+w+" h="+h+" flags=0x"+flags.ToString("X")+", kept "+dockedAt+". Asked by "+who+"."+(who.StartsWith("this")?" Trace: "+trace.Replace("\r\n"," | "):""));
  }
  Marshal.WriteInt32(m.LParam,at,dockedAt.X);Marshal.WriteInt32(m.LParam,at+4,dockedAt.Y);Marshal.WriteInt32(m.LParam,at+8,dockedAt.Width);Marshal.WriteInt32(m.LParam,at+12,dockedAt.Height);
 }
 protected override void WndProc(ref Message m){
  SaveForSessionMessage(m.Msg,m.WParam);
  if(m.Msg==0x46)HoldDockedPlace(ref m);                  // 0x46 = "window position changing"
  if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
  if(m.Msg==0x312&&m.WParam.ToInt32()==1){Close();return;}
  if(m.Msg==shellRestart&&ready){DiagnosticLog.Write("Explorer taskbar was recreated; restoring and closing Compass.");BeginInvoke((Action)delegate{Close();});}
  if(m.Msg==callback&&registered&&!closing){
   int n=m.WParam.ToInt32();if(n==1&&!placing)BeginInvoke((Action)delegate{DockEdge(edge);});
   if(n==2){TopMost=m.LParam==IntPtr.Zero;if(!TopMost)Native.SetWindowPos(Handle,new IntPtr(1),0,0,0,0,0x13);}
  }
  base.WndProc(ref m);
  if(m.Msg==0x47&&registered&&!placing&&!closing)SyncBackground();
  if(registered&&!placing&&!closing&&(m.Msg==6||m.Msg==0x47)){Native.ABD d=Native.Data(Handle);d.Param=m.WParam;Native.SHAppBarMessage(m.Msg==6?6u:9u,ref d);}
  if(m.Msg==0x7E&&ready&&!closing)BeginInvoke((Action)delegate{DockEdge(edge);});
 }
}
sealed class SetupPreview:Control {
 public Edge Edge;
 public SetupPreview(){DoubleBuffered=true;BackColor=Color.FromArgb(23,25,31);AccessibleName="Selected taskbar edge preview";}
 protected override void OnPaint(PaintEventArgs e){
  Graphics g=e.Graphics;float s=Math.Min(Width/640f,Height/210f);g.ScaleTransform(s,s);
  Rectangle screen=new Rectangle(95,10,450,180);
  using(SolidBrush b=new SolidBrush(Color.FromArgb(44,66,95)))g.FillRectangle(b,screen);
  using(Pen border=new Pen(Color.FromArgb(93,113,137),2))g.DrawRectangle(border,screen);
  Rectangle bar=screen;
  if(Edge==Edge.Left)bar.Width=24;if(Edge==Edge.Right){bar.X=screen.Right-24;bar.Width=24;}
  if(Edge==Edge.Top)bar.Height=24;if(Edge==Edge.Bottom){bar.Y=screen.Bottom-24;bar.Height=24;}
  using(SolidBrush b=new SolidBrush(Color.FromArgb(110,196,252)))g.FillRectangle(b,bar);
  for(int i=0;i<5;i++)using(SolidBrush b=new SolidBrush(Color.FromArgb(28,67,93))){
   bool vertical=Edge==Edge.Left||Edge==Edge.Right;
   g.FillRectangle(b,vertical?bar.X+7:bar.X+10+i*23,vertical?bar.Y+10+i*23:bar.Y+7,10,10);
  }
 }
}
sealed class SetupHideButton:Button {
 protected override void OnPaint(PaintEventArgs e){
  if(Enabled){base.OnPaint(e);return;}
  // WinForms' default disabled text is too dark for this surface.
  using(SolidBrush fill=new SolidBrush(Color.FromArgb(34,41,52)))e.Graphics.FillRectangle(fill,ClientRectangle);
  using(Pen border=new Pen(Color.FromArgb(76,89,106)))e.Graphics.DrawRectangle(border,0,0,Width-1,Height-1);
  TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(6,2,Math.Max(0,Width-12),Math.Max(0,Height-4)),Color.FromArgb(180,192,207),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
 }
}
sealed class SetupWindow:Form {
 public const string Caption="Taskbar Compass - Setup";
 public static readonly uint ShowMessage=Native.RegisterWindowMessage("TaskbarCompass.ShowSetup.v1");
 readonly SetupPreview preview=new SetupPreview();
 readonly Label status=new Label();
 readonly RadioButton[] choices=new RadioButton[4];
 Bar bar;bool shuttingDown;Edge chosen=Edge.Left;
 readonly CheckBox keepSetupOpen=new CheckBox();readonly Button hideSetup=new SetupHideButton();
 public SetupWindow(){Icon=AppIdentity.Icon;
  SuspendLayout();Text=Caption;ClientSize=new Size(700,650);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(28,30,36);ForeColor=Color.FromArgb(238,242,248);Font=new Font("Segoe UI",10);
  Controls.Add(new Label{Text="Make this your taskbar.",Location=new Point(28,25),Size=new Size(640,48),Font=new Font("Segoe UI",24)});
  Controls.Add(new Label{Text="Choose an edge, then Continue to apply your working replacement.",Location=new Point(30,82),Size=new Size(640,30)});
  string config=Path.Combine(RecoveryRecord.Folder,"edge.txt");Edge saved;
  if(File.Exists(config)&&Enum.TryParse<Edge>(File.ReadAllText(config).Trim(),out saved)&&Enum.IsDefined(typeof(Edge),saved))chosen=saved;
  for(int n=0;n<4;n++){
   Edge edge=(Edge)n;
   RadioButton c=new RadioButton{Text=edge.ToString(),Appearance=Appearance.Button,TextAlign=ContentAlignment.MiddleCenter,
    Location=new Point(30+n*162,125),Size=new Size(154,44),FlatStyle=FlatStyle.Flat,AccessibleName=edge+" taskbar edge"};
   c.CheckedChanged+=delegate{if(c.Checked){chosen=edge;preview.Edge=edge;preview.Invalidate();StyleChoices();}};
   choices[n]=c;Controls.Add(c);
  }
  preview.SetBounds(30,187,640,210);Controls.Add(preview);
  status.SetBounds(30,414,640,45);Controls.Add(status);
  Button go=new Button{Text="Continue — apply taskbar",Location=new Point(30,475),Size=new Size(365,46),FlatStyle=FlatStyle.Flat,
   BackColor=Color.FromArgb(108,195,251),ForeColor=Color.FromArgb(15,31,44),AccessibleName="Continue - apply taskbar"};
  go.Click+=delegate{Apply();};Controls.Add(go);AcceptButton=go;
  Button restore=new Button{Text="Restore / exit",Location=new Point(415,475),Size=new Size(255,46),FlatStyle=FlatStyle.Flat};
  restore.Click+=delegate{shuttingDown=true;if(bar!=null&&!bar.IsDisposed)bar.Close();Close();};Controls.Add(restore);
  keepSetupOpen.Text="Keep this window open after applying";keepSetupOpen.SetBounds(30,540,375,32);string setupPreference=Path.Combine(RecoveryRecord.Folder,"keep-setup-open.txt");keepSetupOpen.Checked=File.Exists(setupPreference)&&File.ReadAllText(setupPreference).Trim()=="true";Controls.Add(keepSetupOpen);
  hideSetup.Text="Hide setup — keep taskbar";hideSetup.SetBounds(415,535,255,40);hideSetup.FlatStyle=FlatStyle.Flat;hideSetup.BackColor=Color.FromArgb(34,41,52);hideSetup.ForeColor=Color.FromArgb(238,244,251);hideSetup.Click+=delegate{Hide();};Controls.Add(hideSetup);
  var daydice=new Button{Text="Daydice reminders",Location=new Point(30,590),Size=new Size(640,36),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(75,43,105),ForeColor=Color.FromArgb(250,237,255),AccessibleName="Open built-in Daydice reminders"};
  daydice.Click+=delegate{DaydiceIntegration.Open();};Controls.Add(daydice);
  choices[(int)chosen].Checked=true;RefreshStatus();
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ResumeLayout(true);
 }
 // 🤫 rens-groups, 2026-12-02: NO POP-UP WHEN THE EDGE IS ALREADY CHOSEN.
 // Ren: "can we add minimizing or hiding the damn pop up window". The setup window used to open
 // on every start and wait for "Continue", even though the edge was picked long ago.
 // Now: if an edge is already saved, the program starts QUIET. This window is created but never
 // shown, and the bar goes straight up on the saved edge. The window still exists behind the
 // scenes, so "Open taskbar setup..." in the bar's menu brings it up exactly as before.
 // The very first run (no saved edge yet) still shows setup, because there is a choice to make.
 bool startQuiet,quietStartDone;
 public SetupWindow(bool quiet):this(){startQuiet=quiet;}
 protected override void SetVisibleCore(bool value){
  if(startQuiet&&!quietStartDone){
   quietStartDone=true;
   if(!IsHandleCreated)CreateHandle();          // the menu finds this window by its handle, shown or not
   base.SetVisibleCore(false);                  // stay hidden
   BeginInvoke((Action)delegate{Apply();});     // put the bar up on the saved edge
   return;
  }
  base.SetVisibleCore(value);
 }
 void StyleChoices(){
  foreach(RadioButton c in choices)if(c!=null){c.BackColor=c.Checked?Color.FromArgb(64,97,126):Color.FromArgb(38,41,49);c.ForeColor=Color.White;}
 }
 void RefreshStatus(){hideSetup.Enabled=bar!=null&&!bar.IsDisposed;status.Text=bar!=null&&!bar.IsDisposed?
  "Taskbar active. Hide setup or X keeps it running. Reopen setup from the Windows-icon menu or the app shortcut.":
  "Windows' taskbar stays visible until Continue. Restore brings it back.\nIncludes running app icons, a launcher, clock, and live battery meter.";}
 void Apply(){
  Directory.CreateDirectory(RecoveryRecord.Folder);File.WriteAllText(Path.Combine(RecoveryRecord.Folder,"keep-setup-open.txt"),keepSetupOpen.Checked?"true":"false");
  if(bar!=null&&!bar.IsDisposed){bar.DockEdge(chosen);RefreshStatus();if(!keepSetupOpen.Checked)Hide();return;}
  Directory.CreateDirectory(RecoveryRecord.Folder);File.WriteAllText(Path.Combine(RecoveryRecord.Folder,"edge.txt"),chosen.ToString());
  bar=new Bar();bar.FormClosed+=delegate{shuttingDown=true;Close();};
  bar.Show();if(!IsDisposed){RefreshStatus();if(!keepSetupOpen.Checked)Hide();}
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  if(!shuttingDown&&bar!=null&&!bar.IsDisposed&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
  base.OnFormClosing(e);
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==ShowMessage){
   if(bar!=null&&!bar.IsDisposed){chosen=bar.CurrentEdge;choices[(int)chosen].Checked=true;}
   RefreshStatus();Show();WindowState=FormWindowState.Normal;Activate();Native.SetForegroundWindow(Handle);return;
  }
  base.WndProc(ref m);
 }
}
static class Program {
 static string LogPath{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"replacement-validation.txt");}}
 [STAThread]static int Main(string[]args){
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){DiagnosticLog.Write("Unhandled exception: "+e.ExceptionObject);};
  DiagnosticLog.Write("Starting "+Application.ExecutablePath+" version="+Application.ProductVersion+" mode="+(args.Length==0?"setup":args[0]));
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  try{
   if(args.Length>0&&args[0]=="--inspect"){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"replacement-status.txt"),"Foreground="+Native.GetForegroundWindow()+"; Battery="+BatteryMeter.ReadText()+"; State="+Native.State()+"; workspace="+Native.Monitor(true)+"; bars="+String.Join(",",Native.ShellBars().Select(h=>Native.Class(h)+" visible="+Native.IsWindowVisible(h))));return 0;} if(args.Length>0&&args[0]=="--watchdog")return Session.Watch(Int32.Parse(args[1]),args[2]);
   if((args.Length>0&&args[0]=="--restore")||Path.GetFileNameWithoutExtension(Application.ExecutablePath)=="RestoreWindowsTaskbar"){Session.EmergencyRestore();return 0;}
   if(args.Length>0&&args[0]=="--validate-live")return Validate();
   bool owns;using(Mutex single=new Mutex(true,@"Local\TaskbarCompass.Replacement.v2",out owns)){
    if(!owns){
 IntPtr existing=Native.FindWindow(null,SetupWindow.Caption);
 if(existing!=IntPtr.Zero){Native.PostMessage(existing,SetupWindow.ShowMessage,IntPtr.Zero,IntPtr.Zero);return 0;}
 PopupMessage.Show("The replacement is already running. Use its position menu or Restore button.","Taskbar Compass");return 2;
}
if(args.Length==0){
 // Start quiet (no setup pop-up) when an edge has already been chosen and saved. See SetupWindow.
 string savedEdgeFile=Path.Combine(RecoveryRecord.Folder,"edge.txt");Edge savedEdge;
 bool quiet=File.Exists(savedEdgeFile)&&Enum.TryParse<Edge>(File.ReadAllText(savedEdgeFile).Trim(),out savedEdge)&&Enum.IsDefined(typeof(Edge),savedEdge);
 DaydiceIntegration.StartSafely();try{Application.Run(new SetupWindow(quiet));}finally{DaydiceIntegration.Stop();}return 0;
}
    using(Bar b=new Bar()){
     if(args.Length>0&&args[0].StartsWith("--validation-"))ConfigureValidation(b,args[0].EndsWith("crash"),args[0].EndsWith("hang"));
     bool validation=args.Any(a=>a.StartsWith("--validation-"));if(!validation)DaydiceIntegration.StartSafely();
     try{Application.Run(b);}finally{if(!validation)DaydiceIntegration.Stop();}return b.Failure==null?0:1;
    }
   }
  }catch(Exception ex){
   DiagnosticLog.Write("Fatal UI/startup exception: "+ex);
   try{if(File.Exists(RecoveryRecord.FileName)){RecoveryRecord r=RecoveryRecord.Load();r.Restore();r.Clear();}}catch{}
   if(args.Length>0&&args[0]=="--validate-live")File.AppendAllText(LogPath,"FAIL: "+ex+"\r\n");
   else PopupMessage.Show("Taskbar Compass stopped.\n"+ex.Message,"Taskbar Compass");return 1;
  }finally{DiagnosticLog.Write("Process main returning.");}
 }
 static void ConfigureValidation(Bar b,bool crash,bool hang){
  int step=0;Form first=null,second=null;
  System.Windows.Forms.Timer t=new System.Windows.Forms.Timer{Interval=1200};
  t.Tick+=delegate{
   try{
    if(!b.Ready)return;
    if(hang&&step==0){DiagnosticLog.Write("Validation: simulating blocked UI for 18 seconds.");Thread.Sleep(18000);t.Stop();t.Dispose();b.Close();return;}
    if(step==0){
     if(Native.ReplacedShellBars().Any(Native.IsWindowVisible))throw new Exception("The primary native taskbar is still visible.");
     if(Native.ShellBars().Except(Native.ReplacedShellBars()).Any(h=>!Native.IsWindowVisible(h)))throw new Exception("A secondary native taskbar was hidden.");
     File.AppendAllText(LogPath,"PASS: primary native taskbar hidden; secondary native taskbars visible.\r\n");
    }
    if(step<8 && step%2==0)b.DockEdge((Edge)(step/2)); if(step<8 && step%2==1){
     Edge e=(Edge)(step/2);Rectangle monitor=Native.Monitor(false),work=Native.Monitor(true),bar=b.Bounds;
     bool valid=e==Edge.Left?work.Left>=bar.Right:e==Edge.Right?work.Right<=bar.Left:e==Edge.Top?work.Top>=bar.Bottom:work.Bottom<=bar.Top;
     bool anchored=e==Edge.Left?Math.Abs(bar.Left-monitor.Left)<=3:e==Edge.Right?Math.Abs(bar.Right-monitor.Right)<=3:
      e==Edge.Top?Math.Abs(bar.Top-monitor.Top)<=3:Math.Abs(bar.Bottom-monitor.Bottom)<=3;
     if(!valid||!anchored)throw new Exception("Incorrect appbar bounds/work area: "+e+" "+bar+" "+work);
     File.AppendAllText(LogPath,"PASS: real "+e+" placement and reserved work area: "+bar+" / "+work+"\r\n");
    }
    if(step==8){
     first=new Form{Text="Compass validation window A",Size=new Size(420,250),StartPosition=FormStartPosition.CenterScreen};first.Show();
     second=new Form{Text="Compass validation window B",Size=new Size(420,250),StartPosition=FormStartPosition.CenterScreen};second.Show();
     Native.ShowWindow(first.Handle,6);Native.Activate(first.Handle);
    }
    if(step==9){
     if(Native.IsIconic(first.Handle))throw new Exception("Minimized window did not restore.");
     File.AppendAllText(LogPath,"PASS: minimized test window restored; foreground activation is checked separately by user-interface testing.\r\n");
     first.Close();second.Close();t.Stop();t.Dispose();
     if(crash){File.AppendAllText(LogPath,"Simulating abrupt replacement exit (watchdog must restore).\r\n");Environment.Exit(47);}
     else b.Close();
    }step++;
   }catch(Exception ex){File.AppendAllText(LogPath,"FAIL: "+ex+"\r\n");t.Stop();t.Dispose();if(first!=null)first.Close();if(second!=null)second.Close();b.Failure=ex.Message;b.Close();}
  };t.Start();
 }
 static int Validate(){
  if(File.Exists(RecoveryRecord.FileName))throw new Exception("Restore the running replacement before validation.");
  BatteryMeter.ValidateReadings();uint original=Native.State();Rectangle work=Native.Monitor(true);
  Dictionary<IntPtr,bool> visible=Native.ShellBars().ToDictionary(h=>h,h=>Native.IsWindowVisible(h));
  File.WriteAllText(LogPath,"Taskbar Compass replacement live validation\r\n"+DateTime.Now+"\r\nOriginal state: "+original+"; work area: "+work+"\r\n");
  foreach(string mode in new[]{"--validation-normal","--validation-crash"}){
   using(Process child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,mode){UseShellExecute=false})){
    if(!child.WaitForExit(22000)){child.Kill();child.WaitForExit();throw new Exception("Validation child timed out.");}
    if(child.ExitCode!=(mode.EndsWith("crash")?47:0))throw new Exception("Validation child failed: "+child.ExitCode);
   }
   Stopwatch wait=Stopwatch.StartNew();while(wait.ElapsedMilliseconds<6000&&File.Exists(RecoveryRecord.FileName))Thread.Sleep(200);
   bool restored=Native.State()==original&&Native.Monitor(true)==work&&visible.All(x=>!Native.IsWindow(x.Key)||Native.IsWindowVisible(x.Key)==x.Value);
   if(!restored)throw new Exception("Native state, visibility or work area did not restore after "+mode);
   File.AppendAllText(LogPath,"PASS: native visibility, auto-hide state, and work area restored after "+mode+".\r\n");
  }
  File.AppendAllText(LogPath,"PASS: battery charging, discharging, absent, and unknown status mappings. Live reading: "+BatteryMeter.ReadText()+"\r\nPASS: live replacement validation completed.\r\n");return 0;
 }
}
}
