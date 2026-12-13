using System;using System.IO;using System.Linq;using System.Drawing;using System.Globalization;using System.Runtime.InteropServices;using System.Text;using System.Windows.Forms;using System.Collections.Generic;
namespace CompassBar {
sealed class Pet {
 public string Name,Species,Emoji,Food,Reaction;public int BasePrice;
 public decimal Price{get{return Decimal.Floor(BasePrice*100m/3m)/100m;}}
 // Original indexes, prices and identities stay stable for existing saves.
 public static readonly Pet[] All={
  new Pet{Name="Bert",Species="Mouse",Emoji="\U0001F42D",Food="\U0001F9C0",Reaction="Squeak! Thanks for the cheese!",BasePrice=0},
  new Pet{Name="Bark",Species="Dog",Emoji="\U0001F436",Food="\U0001F9B4",Reaction="Woof! Thanks for the treat!",BasePrice=300},
  new Pet{Name="Sulverster",Species="Cat",Emoji="\U0001F431",Food="\U0001F41F",Reaction="Purr... A tasty fish!",BasePrice=100},
  new Pet{Name="Pippin",Species="Penguin",Emoji="\U0001F427",Food="\U0001F41F",Reaction="Happy flipper dance!",BasePrice=150},
  new Pet{Name="Clover",Species="Rabbit",Emoji="\U0001F430",Food="\U0001F955",Reaction="A carrot-powered happy hop!",BasePrice=75},
  new Pet{Name="Ember",Species="Fox",Emoji="\U0001F98A",Food="\U0001F353",Reaction="A berry good snack. Tail swish!",BasePrice=250},
  new Pet{Name="Sprout",Species="Frog",Emoji="\U0001F438",Food="\U0001FAB0",Reaction="Ribbit! Five-star fly dining!",BasePrice=400},
  new Pet{Name="Hoot",Species="Owl",Emoji="\U0001F989",Food="\U0001FAB1",Reaction="Hoo ordered the delicious snack?",BasePrice=600},
  new Pet{Name="Bamboo",Species="Panda",Emoji="\U0001F43C",Food="\U0001F38D",Reaction="Crunch, munch, happy panda!",BasePrice=850},
  new Pet{Name="Cinder",Species="Dragon",Emoji="\U0001F432",Food="\U0001F356",Reaction="A tiny flame of appreciation!",BasePrice=1200}};
}
sealed class PetWallet {
 bool recoveredBackup;
 public const decimal ActiveSecondsPerCoin=180m;
 public decimal Coins;public int Equipped;
 public bool[] Owned=new bool[Pet.All.Length];public int[] Snacks=new int[Pet.All.Length];public string[] Names=new string[Pet.All.Length];
 readonly HashSet<string> rewardedReminders=new HashSet<string>(StringComparer.Ordinal);
 public PetWallet(){Owned[0]=true;}
 public Pet Current{get{return Pet.All[Equipped];}}
 public string CurrentName{get{return DisplayName(Equipped);}}
 public string DisplayName(int index){return String.IsNullOrEmpty(Names[index])?Pet.All[index].Name:Names[index];}
 string FileName{get{return Path.Combine(Preferences.Folder,"pets.txt");}}
 public static string CleanName(string name){name=(name??"").Trim().Normalize(NormalizationForm.FormC);if(name.Any(Char.IsControl)||new StringInfo(name).LengthInTextElements>24)throw new InvalidOperationException("Use up to 24 characters, without line breaks or control characters.");return name;}
 public void Load(){
  Coins=0;Equipped=0;Owned=new bool[Pet.All.Length];Owned[0]=true;Snacks=new int[Pet.All.Length];Names=new string[Pet.All.Length];recoveredBackup=false;rewardedReminders.Clear();
  if(!File.Exists(FileName)&&!File.Exists(FileName+".bak")){int old;string legacy=Path.Combine(Preferences.Folder,"bert-snacks.txt");if(File.Exists(legacy)&&Int32.TryParse(File.ReadAllText(legacy),out old))Snacks[0]=Math.Max(0,old);return;}
  try{ReadSave(File.ReadAllLines(FileName));}catch(IOException){if(!File.Exists(FileName+".bak"))throw;ReadSave(File.ReadAllLines(FileName+".bak"));recoveredBackup=true;}
 }
 void ReadSave(string[] lines){
  decimal coins;int equipped;
  if(lines.Length<4||!Decimal.TryParse(lines[0],NumberStyles.Number,CultureInfo.InvariantCulture,out coins)||coins<0||coins>1000000000m||!Int32.TryParse(lines[2],out equipped))throw new IOException("Your pet save could not be read. It has been kept unchanged.");
  string[] owned=lines[1].Split(','),snacks=lines[3].Split(',');int count=owned.Length;
  if((count!=3&&count!=Pet.All.Length)||snacks.Length!=count||equipped<0||equipped>=count)throw new IOException("Invalid pet save. It has been kept unchanged.");
  var nextOwned=new bool[Pet.All.Length];var nextSnacks=new int[Pet.All.Length];var nextNames=new string[Pet.All.Length];
  for(int i=0;i<count;i++){int value;if((owned[i]!="0"&&owned[i]!="1")||!Int32.TryParse(snacks[i],out value)||value<0)throw new IOException("Invalid pet save. It has been kept unchanged.");nextOwned[i]=owned[i]=="1";nextSnacks[i]=value;}
  if(lines.Length>=5){string[] encoded=lines[4].Split(',');if(encoded.Length!=count)throw new IOException("Invalid saved pet names.");try{for(int i=0;i<count;i++)nextNames[i]=CleanName(new UTF8Encoding(false,true).GetString(Convert.FromBase64String(encoded[i])));}catch(Exception error){if(error is ArgumentException||error is FormatException||error is InvalidOperationException)throw new IOException("Invalid saved pet names.",error);throw;}}
  var nextRewards=new HashSet<string>(StringComparer.Ordinal);
  if(lines.Length>=6&&!String.IsNullOrEmpty(lines[5]))foreach(string encoded in lines[5].Split(',')){
   try{string id=Encoding.UTF8.GetString(Convert.FromBase64String(encoded));ValidateReminderId(id);nextRewards.Add(id);}catch(Exception error){if(error is FormatException||error is ArgumentException)throw new IOException("Invalid reminder reward ledger.",error);throw;}
  }
  Owned=nextOwned;Snacks=nextSnacks;Names=nextNames;Owned[0]=true;Coins=coins;Equipped=Owned[equipped]?equipped:0;
  rewardedReminders.Clear();foreach(string id in nextRewards)rewardedReminders.Add(id);
 }
 public void Save(){
  Directory.CreateDirectory(Preferences.Folder);string temp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(FileStream stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough)){
    using(StreamWriter writer=new StreamWriter(stream)){
     string savedNames=String.Join(",",Names.Select(x=>Convert.ToBase64String(Encoding.UTF8.GetBytes(x??""))));
     string savedRewards=String.Join(",",rewardedReminders.OrderBy(x=>x,StringComparer.Ordinal).Select(x=>Convert.ToBase64String(Encoding.UTF8.GetBytes(x))));
     string[] lines={Coins.ToString(CultureInfo.InvariantCulture),String.Join(",",Owned.Select(x=>x?"1":"0")),Equipped.ToString(CultureInfo.InvariantCulture),String.Join(",",Snacks.Select(x=>x.ToString(CultureInfo.InvariantCulture))),savedNames,savedRewards};
     foreach(string line in lines)writer.WriteLine(line);writer.Flush();stream.Flush(true);
    }
   }
   if(File.Exists(FileName))File.Replace(temp,FileName,recoveredBackup?null:FileName+".bak");else File.Move(temp,FileName);recoveredBackup=false;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public void Earn(double seconds,bool idle){if(idle||Double.IsNaN(seconds)||Double.IsInfinity(seconds)||seconds<=0||seconds>5)return;Coins=Math.Min(1000000000m,Coins+(decimal)seconds/ActiveSecondsPerCoin);}
 public void Select(int index){
  if(index<0||index>=Pet.All.Length)throw new ArgumentOutOfRangeException("index");if(!Owned[index]&&Coins<Pet.All[index].Price)throw new InvalidOperationException("You need more coins to unlock this pet.");
  decimal oldCoins=Coins;int oldEquipped=Equipped;bool oldOwned=Owned[index];if(!Owned[index]){Coins-=Pet.All[index].Price;Owned[index]=true;}Equipped=index;
  try{Save();}catch{Coins=oldCoins;Equipped=oldEquipped;Owned[index]=oldOwned;throw;}
 }
 public void Rename(int index,string name){if(index<0||index>=Pet.All.Length)throw new ArgumentOutOfRangeException("index");if(!Owned[index])throw new InvalidOperationException("Unlock this pet before naming it.");string clean=CleanName(name),old=Names[index];Names[index]=clean;try{Save();}catch{Names[index]=old;throw;}}
 static void ValidateReminderId(string id){if(String.IsNullOrEmpty(id)||id.Length>128||id.Any(c=>!Char.IsLetterOrDigit(c)&&c!='@'&&c!='-'&&c!='_'))throw new ArgumentException("Invalid reminder reward ID.");}
 public int GrantReminderReward(string id){
  ValidateReminderId(id);if(rewardedReminders.Contains(id))return 0;
  if(Coins>999999995m)throw new InvalidOperationException("Your coin wallet is full. Spend some coins before claiming this reward.");
  decimal old=Coins;Coins+=5m;rewardedReminders.Add(id);
  try{Save();}catch{Coins=old;rewardedReminders.Remove(id);throw;}
  return 5;
 }
 public void Feed(){int before=Snacks[Equipped];Snacks[Equipped]=before==Int32.MaxValue?before:before+1;try{Save();}catch{Snacks[Equipped]=before;throw;}}
}
static class IdleTime {
 [StructLayout(LayoutKind.Sequential)]struct LastInput {public uint Size,Tick;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref LastInput input);
 public static bool IsIdle(){LastInput input=new LastInput{Size=(uint)Marshal.SizeOf(typeof(LastInput))};return !GetLastInputInfo(ref input)||unchecked((uint)Environment.TickCount-input.Tick)>=300000u;}
}
sealed class PetNameWindow:Form {
 readonly GlassTextBox input=new GlassTextBox();readonly Label error=new Label();
 public PetNameWindow(PetWallet wallet,int index,Action changed){
  Text="Name your "+Pet.All[index].Species.ToLowerInvariant();Icon=AppIdentity.Icon;ClientSize=new Size(420,210);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;BackColor=Color.FromArgb(29,19,46);ForeColor=Color.FromArgb(246,232,255);Font=new Font("Segoe UI",10);
  Controls.Add(new Label{Text="A name for your little companion",AutoSize=true,Location=new Point(20,18)});
  input.SetBounds(20,48,380,32);input.MaxLength=96;input.Text=wallet.Names[index]??"";Controls.Add(input);
  Controls.Add(new Label{Text="Up to 24 characters. Leave blank for "+Pet.All[index].Name+".",Location=new Point(20,88),Size=new Size(380,24),ForeColor=Color.FromArgb(187,168,207)});
  error.SetBounds(20,113,380,42);error.ForeColor=Color.FromArgb(255,154,183);Controls.Add(error);
  var save=new Button{Text="Save name",Location=new Point(148,165),Size=new Size(122,30),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(78,49,107),ForeColor=ForeColor};save.Click+=delegate{try{wallet.Rename(index,input.Text);changed();DialogResult=DialogResult.OK;Close();}catch(Exception ex){error.Text=ex.Message;}};Controls.Add(save);AcceptButton=save;
  var cancel=new Button{Text="Cancel",Location=new Point(280,165),Size=new Size(120,30),DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(46,33,63),ForeColor=ForeColor};Controls.Add(cancel);CancelButton=cancel;
 }
}
sealed class PetShop:Form {
 readonly Label balance=new Label();readonly Button[] buttons=new Button[Pet.All.Length],rename=new Button[Pet.All.Length];readonly Label[] names=new Label[Pet.All.Length];readonly PetWallet wallet;readonly Action changed;
 readonly FlowLayoutPanel cards=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=true,Padding=new Padding(12)};
 readonly System.Windows.Forms.Timer refresh=new System.Windows.Forms.Timer{Interval=1000};
 public PetShop(PetWallet state,Action changedAction){
  wallet=state;changed=changedAction;Text="Pet Shop - ten little companions";Icon=AppIdentity.Icon;ClientSize=new Size(740,620);MinimumSize=new Size(600,440);StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(22,18,33);ForeColor=Color.FromArgb(246,236,255);
  var header=new Panel{Dock=DockStyle.Top,Height=124};header.Controls.Add(new Label{Text="Find your taskbar companion",Location=new Point(24,15),Size=new Size(680,32),Font=new Font("Segoe UI Semibold",19)});
  balance.SetBounds(24,53,670,25);balance.ForeColor=Color.FromArgb(255,217,110);header.Controls.Add(balance);
  header.Controls.Add(new Label{Text="1 coin every 3 active minutes. No coins after 5 minutes AFK.\nPrices are one third too. Owned pets equip and rename for free.",Location=new Point(24,84),Size=new Size(680,38),ForeColor=Color.FromArgb(185,166,204)});
  var footer=new Panel{Dock=DockStyle.Bottom,Height=54,Padding=new Padding(14,10,20,10)};var close=new Button{Text="Close",Dock=DockStyle.Right,Width=124,DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(48,34,67),ForeColor=ForeColor};close.Click+=delegate{Close();};footer.Controls.Add(close);CancelButton=close;
  Controls.Add(cards);Controls.Add(footer);Controls.Add(header);
  for(int i=0;i<Pet.All.Length;i++){
   int index=i;Pet pet=Pet.All[i];var card=new Panel{Width=336,Height=150,Margin=new Padding(6),BackColor=Color.FromArgb(39,28,54)};cards.Controls.Add(card);
   card.Controls.Add(new Label{Text=pet.Emoji,Location=new Point(12,13),Size=new Size(46,45),Font=new Font("Segoe UI Emoji",25)});
   var name=new Label{Location=new Point(65,14),Size=new Size(255,28),Font=new Font("Segoe UI Semibold",13),AutoEllipsis=true,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};names[i]=name;card.Controls.Add(name);
   card.Controls.Add(new Label{Text=pet.Species+" / "+(pet.Price==0?"Free forever":pet.Price+" coins"),Location=new Point(65,47),Size=new Size(255,24),ForeColor=Color.FromArgb(188,167,210)});
   var button=new Button{Location=new Point(12,94),Size=new Size(166,36),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(85,49,114),ForeColor=ForeColor};buttons[i]=button;card.Controls.Add(button);
   var nameButton=new Button{Text="Name...",Location=new Point(188,94),Size=new Size(132,36),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(53,40,70),ForeColor=ForeColor};rename[i]=nameButton;card.Controls.Add(nameButton);
   button.Click+=delegate{try{wallet.Select(index);changed();UpdateButtons();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Pet Shop");}};
   nameButton.Click+=delegate{using(var dialog=new PetNameWindow(wallet,index,delegate{changed();UpdateButtons();}))dialog.ShowDialog(this);};
  }
  cards.Resize+=delegate{LayoutCards();};AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;refresh.Tick+=delegate{UpdateButtons();};Shown+=delegate{LayoutCards();refresh.Start();};UpdateButtons();
 }
 void LayoutCards(){int columns=cards.ClientSize.Width>=650?2:1;int width=Math.Max(324,(cards.ClientSize.Width-cards.Padding.Horizontal-24)/columns-12);foreach(Panel card in cards.Controls)card.Width=width;}
 void UpdateButtons(){balance.Text="Your coins: "+wallet.Coins.ToString("0.0",CultureInfo.CurrentCulture)+" / "+wallet.Owned.Count(v=>v)+" of "+Pet.All.Length+" companions";for(int i=0;i<Pet.All.Length;i++){names[i].Text=wallet.DisplayName(i);names[i].AccessibleName=wallet.DisplayName(i)+", "+Pet.All[i].Species;buttons[i].Text=wallet.Equipped==i?"Equipped":wallet.Owned[i]?"Equip":"Unlock / "+Pet.All[i].Price;buttons[i].Enabled=wallet.Equipped!=i&&(wallet.Owned[i]||wallet.Coins>=Pet.All[i].Price);rename[i].Enabled=wallet.Owned[i];}}
 protected override void Dispose(bool disposing){if(disposing)refresh.Dispose();base.Dispose(disposing);}
}
}
