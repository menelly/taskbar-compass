using System;using System.Collections.Generic;using System.Linq;
using C=System.Windows.Controls;using W=System.Windows;
public sealed class ReminderEntry {
 public string Id {get;set;}public string GoalId {get;set;}public string Title {get;set;}
 public DateTime Due {get;set;}public bool Completed {get;set;}public DateTime? CompletedAt {get;set;}
}
public sealed class GlassReminderList:GlassHost {
 readonly C.StackPanel rows=new C.StackPanel();readonly C.ScrollViewer scroll;readonly C.ControlTemplate checkbox;
 public GlassReminderList(){
  scroll=new C.ScrollViewer{Content=rows,Background=Glass,BorderBrush=Edge,BorderThickness=new W.Thickness(1),Padding=new W.Thickness(6),VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto};SetChild(scroll);
  checkbox=(C.ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='CheckBox'><Grid Margin='4,6'><Grid.ColumnDefinitions><ColumnDefinition Width='25'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions><Border Width='18' Height='18' Background='#30CCA4FF' BorderBrush='#A0D7B3FF' BorderThickness='1' VerticalAlignment='Center'><TextBlock Name='tick' Text='&#x2713;' Foreground='#9AF0CD' Visibility='Hidden' HorizontalAlignment='Center'/></Border><ContentPresenter Grid.Column='1' VerticalAlignment='Center'/></Grid><ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='tick' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.65'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 }
 public void SetEntries(IEnumerable<ReminderEntry> entries,bool active,Action<string> complete){
  double offset=scroll.VerticalOffset;rows.Children.Clear();int count=0;
  foreach(var item in entries.OrderBy(e=>e.Completed).ThenBy(e=>e.Due)){
   count++;var text=new C.TextBlock{Text=item.Title+"\n"+item.Due.ToString("MMM d, h:mm tt")+(item.Completed?" / Completed":" / +5 coins"),TextWrapping=W.TextWrapping.Wrap};
   var box=new C.CheckBox{Content=text,Foreground=Ink,IsChecked=item.Completed,IsEnabled=active&&!item.Completed&&item.Due<=DateTime.Now,Template=checkbox};
   string id=item.Id;box.Checked+=delegate{complete(id);};rows.Children.Add(box);
  }
  if(count==0)rows.Children.Add(new C.TextBlock{Text="Your scheduled reminders will appear here.\nCheck one off when it is due to earn 5 coins.",Foreground=Ink,Margin=new W.Thickness(8),TextWrapping=W.TextWrapping.Wrap});
  scroll.ScrollToVerticalOffset(offset);
 }
}
