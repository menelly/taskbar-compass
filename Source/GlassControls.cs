// Project origin: DAYDICE-COMPASS-6F7291B0-47C8-42D8-A893-44A836A25D52; user-directed project, ChatGPT-assisted. Preserve attribution.
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using W = System.Windows;
using C = System.Windows.Controls;
using M = System.Windows.Media;

// Native WinForms edit/list HWNDs cannot alpha-blend their backgrounds. Host
// WPF controls over ElementHost's parent-background capture instead.
public class GlassHost : UserControl {
    protected readonly ElementHost host;
    protected static readonly M.Brush Ink = Brush(255, 250, 237, 255);
    protected static readonly M.Brush Glass = Brush(48, 204, 164, 255);
    protected static readonly M.Brush Edge = Brush(110, 215, 179, 255);
    protected static M.Brush Brush(byte a, byte r, byte g, byte b) {
        var brush = new M.SolidColorBrush(M.Color.FromArgb(a,r,g,b));
        brush.Freeze(); return brush;
    }
    public GlassHost() {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 29;
        host = new ElementHost { Dock = DockStyle.Fill, BackColorTransparent = true };
        Controls.Add(host);
    }
    protected void SetChild(W.FrameworkElement child) {
        child.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty,new M.FontFamily("Segoe UI"));
        child.SetValue(System.Windows.Documents.TextElement.FontSizeProperty,14.0);
        host.Child=child;
    }
    public void RefreshGlass() { host.Invalidate(true); Invalidate(true); }
}

public class GlassTextBox : GlassHost {
    protected readonly C.TextBox edit;
    public GlassTextBox() {
        edit=new C.TextBox {
            Background=Glass, Foreground=Ink, CaretBrush=Ink,
            BorderBrush=Edge, BorderThickness=new W.Thickness(1),
            Padding=new W.Thickness(6,3,6,3),
            VerticalContentAlignment=W.VerticalAlignment.Center
        };
        SetChild(edit);
        edit.TextChanged += delegate { OnTextChanged(EventArgs.Empty); };
    }
    public override string Text { get { return edit == null ? "" : edit.Text; } set { if(edit!=null) edit.Text=value??""; } }
    public int MaxLength { get { return edit.MaxLength; } set { edit.MaxLength=value; } }
    public void Clear() { edit.Clear(); }
}

public class GlassListBox : GlassHost {
    readonly C.ListBox list;
    public GlassListBox() {
        list=new C.ListBox {
            Background=Glass, Foreground=Ink, BorderBrush=Edge,
            BorderThickness=new W.Thickness(1), Padding=new W.Thickness(4)
        };
        var itemStyle=new W.Style(typeof(C.ListBoxItem));
        itemStyle.Setters.Add(new W.Setter(C.Control.ForegroundProperty,Ink));
        itemStyle.Setters.Add(new W.Setter(C.Control.PaddingProperty,new W.Thickness(5)));
        // Fully define selection visuals so OS themes cannot inject a white row.
        itemStyle.Setters.Add(new W.Setter(C.Control.TemplateProperty,
            (C.ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ListBoxItem'>"+
            "<Border Name='glassRow' Background='Transparent' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border>"+
            "<ControlTemplate.Triggers><Trigger Property='IsSelected' Value='True'><Setter TargetName='glassRow' Property='Background' Value='#706C4592'/></Trigger>"+
            "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='glassRow' Property='BorderBrush' Value='#A0E0B9FF'/><Setter TargetName='glassRow' Property='BorderThickness' Value='1'/></Trigger></ControlTemplate.Triggers></ControlTemplate>")));
        list.ItemContainerStyle=itemStyle;
        SetChild(list);
    }
    public C.ItemCollection Items { get { return list.Items; } }
    public int SelectedIndex { get { return list.SelectedIndex; } set { list.SelectedIndex=value; } }
}

public class GlassNumber : GlassTextBox {
    public decimal Minimum { get; set; }
    public decimal Maximum { get; set; }
    decimal last=1;
    public GlassNumber() {
        Minimum=1;Maximum=10;Text="1";
        edit.LostKeyboardFocus += delegate { Value=Value; };
        edit.PreviewKeyDown += delegate(object sender,System.Windows.Input.KeyEventArgs e) {
            if(e.Key==System.Windows.Input.Key.Up){Value=Math.Min(Maximum,Value+1);e.Handled=true;}
            if(e.Key==System.Windows.Input.Key.Down){Value=Math.Max(Minimum,Value-1);e.Handled=true;}
        };
    }
    public decimal Value {
        get { decimal value;if(decimal.TryParse(Text,NumberStyles.Integer,CultureInfo.CurrentCulture,out value))last=Math.Max(Minimum,Math.Min(Maximum,value));return last; }
        set { last=Math.Max(Minimum,Math.Min(Maximum,value));Text=last.ToString(CultureInfo.CurrentCulture); }
    }
}

public class GlassClock : GlassTextBox {
    DateTime last=DateTime.Today.AddHours(13);
    public GlassClock() {
        MaxLength=12;Text=last.ToString("h:mm tt",CultureInfo.CurrentCulture);
        edit.LostKeyboardFocus += delegate {
            DateTime parsed;
            if(DateTime.TryParse(Text,CultureInfo.CurrentCulture,DateTimeStyles.NoCurrentDateDefault,out parsed))Value=parsed;
            else Text=last.ToString("h:mm tt",CultureInfo.CurrentCulture);
        };
        edit.PreviewKeyDown += delegate(object sender,System.Windows.Input.KeyEventArgs e) {
            if(e.Key==System.Windows.Input.Key.Up){Value=Value.AddMinutes(1);e.Handled=true;}
            if(e.Key==System.Windows.Input.Key.Down){Value=Value.AddMinutes(-1);e.Handled=true;}
        };
    }
    public DateTime Value {
        get { DateTime value;if(!DateTime.TryParse(Text,CultureInfo.CurrentCulture,DateTimeStyles.NoCurrentDateDefault,out value))throw new InvalidOperationException("Enter a valid time, for example 1:00 PM.");last=DateTime.Today.Add(value.TimeOfDay);return last; }
        set { last=value;Text=value.ToString("h:mm tt",CultureInfo.CurrentCulture); }
    }
}

public class GlassCombo : GlassHost {
    readonly C.ComboBox combo;
    public event EventHandler SelectedIndexChanged;
    public GlassCombo() {
        combo=new C.ComboBox { Foreground=Ink,Background=Glass,BorderBrush=Edge };
        combo.Template=(C.ControlTemplate)System.Windows.Markup.XamlReader.Parse(
        "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBox'>"+
        "<Grid><Border Background='#30CCA4FF' BorderBrush='#6ED7B3FF' BorderThickness='1'/>"+
        "<ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}' Background='Transparent'>"+
        "<ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='{TemplateBinding Background}'><TextBlock Text='v' Foreground='#FAEDFF' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,9,0'/></Border></ControlTemplate></ToggleButton.Template></ToggleButton>"+
        "<ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' Margin='8,0,28,0' VerticalAlignment='Center'/>"+
        "<Popup Name='PART_Popup' IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False'>"+
        "<Border Background='#EB28143F' BorderBrush='#6ED7B3FF' BorderThickness='1' MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}'>"+
        "<ScrollViewer MaxHeight='220'><ItemsPresenter/></ScrollViewer></Border></Popup></Grid></ControlTemplate>");
        var style=new W.Style(typeof(C.ComboBoxItem));
        style.Setters.Add(new W.Setter(C.Control.ForegroundProperty,Ink));
        style.Setters.Add(new W.Setter(C.Control.PaddingProperty,new W.Thickness(8,5,8,5)));
        style.Setters.Add(new W.Setter(C.Control.TemplateProperty,
            (C.ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBoxItem'>"+
            "<Border Name='row' Background='Transparent' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border>"+
            "<ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='row' Property='Background' Value='#706C4592'/></Trigger></ControlTemplate.Triggers></ControlTemplate>")));
        combo.ItemContainerStyle=style;
        combo.SelectionChanged += delegate { if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty); };
        SetChild(combo);
    }
    public C.ItemCollection Items { get { return combo.Items; } }
    public int SelectedIndex { get { return combo.SelectedIndex; } set { combo.SelectedIndex=value; } }
}
