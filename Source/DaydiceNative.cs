// Project origin: DAYDICE-COMPASS-6F7291B0-47C8-42D8-A893-44A836A25D52; user-directed project, ChatGPT-assisted. Preserve attribution.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;

public sealed class Goal {
    public string Id { get; set; }
    public string Title { get; set; }
    public bool Daily { get; set; }
    public bool Fixed { get; set; }
    public int Start { get; set; }
    public int End { get; set; }
    public int Count { get; set; }
    public int[] Times { get; set; }
    public List<DateTime> Due { get; set; }
}
public sealed class Preferences {
    public List<Goal> Goals { get; set; }
    public int Theme { get; set; }
    public bool Penguin { get; set; }
    public bool Plain { get; set; }
    public DateTime LastNotificationMinute { get; set; }
    public List<ReminderEntry> Reminders { get; set; }
    public Preferences() { Goals = new List<Goal>(); Reminders=new List<ReminderEntry>(); Theme = 1; }
}
public sealed class Daydice : Form {
    readonly string file;
    readonly Preferences prefs;
    readonly JavaScriptSerializer json = new JavaScriptSerializer{MaxJsonLength=16777216};
    readonly Random random = new Random();
    readonly NotifyIcon tray;
    readonly Timer reminderTimer;
    readonly Func<bool> rewardsActive;
    readonly Func<string,int> awardReminder;
    readonly GlassReminderList checklist=new GlassReminderList{Width=475,Height=270};
    readonly Label checklistStatus=new Label{AutoSize=true,MaximumSize=new Size(475,0)};
    readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill, DrawMode = TabDrawMode.OwnerDrawFixed, SizeMode = TabSizeMode.Fixed, ItemSize = new Size(150, 37) };
    readonly Label penguin = new Label { Dock = DockStyle.Right, Width = 80, Font = new Font("Segoe UI Emoji", 27), TextAlign = ContentAlignment.MiddleCenter, Text = "\U0001F427" };
    readonly GlassListBox randomGoals = new GlassListBox { Width = 475, Height = 170 };
    readonly GlassListBox fixedGoals = new GlassListBox { Width = 475, Height = 170 };
    bool quitting;
    DateTime lastNotificationMinute=DateTime.MinValue;
    DateTime retrySchedulingAt=DateTime.MinValue;
    readonly List<Label> scheduleLabels=new List<Label>();
    readonly Dictionary<Goal,DateTime> renewalDates=new Dictionary<Goal,DateTime>();
    string scheduleMessage="Reminders use separate minute slots.";

    public Daydice(string path) : this(path, false) { }
    public Daydice(string path, bool embedded) : this(path,embedded,null,null) { }
    public Daydice(string path, bool embedded,Func<bool> active,Func<string,int> award) {
        rewardsActive=active;awardReminder=award;
        file = path;
        prefs = File.Exists(file) ? json.Deserialize<Preferences>(File.ReadAllText(file)) : new Preferences();
        if(prefs.Reminders==null)prefs.Reminders=new List<ReminderEntry>();
        foreach(var entry in prefs.Reminders)if(entry.Due.Kind==DateTimeKind.Utc)entry.Due=entry.Due.ToLocalTime();
        lastNotificationMinute=ReminderScheduler.Minute(prefs.LastNotificationMinute);
        // JavaScriptSerializer restores /Date(...)/ values as UTC. Compare local
        // reminder times consistently after restarting or embedding the app.
        foreach(var goal in prefs.Goals)
            if(goal.Due!=null)goal.Due=goal.Due.Select(at=>at.Kind==DateTimeKind.Utc?at.ToLocalTime():at).ToList();
        int repaired=ReminderScheduler.Repair(prefs.Goals);
        if(repaired>0){scheduleMessage=repaired+" overlapping reminder(s) moved to free minutes. See Next.";Save();}
        if(EnsureReminderEntries())Save();
        Text = "Daydice";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(795, 565);
        MinimumSize = new Size(565, 550);
        StartPosition = FormStartPosition.CenterScreen;
        var banner = new Panel { Dock = DockStyle.Top, Height = 85, BackColor = Color.FromArgb(31, 16, 57), ForeColor = Color.FromArgb(247, 227, 255) };
        banner.Paint += delegate(object sender, PaintEventArgs e) { PaintScene(e.Graphics, banner.ClientRectangle, prefs.Theme); };
        tabs.DrawItem += DrawTab;
        banner.Controls.Add(new Label { Dock = DockStyle.Fill, Padding = new Padding(16,0,0,0), TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 22, FontStyle.Bold), Text = "Daydice", BackColor = Color.Transparent });
        penguin.BackColor = Color.Transparent;
        banner.Controls.Add(penguin);
        Controls.Add(tabs);
        Controls.Add(banner);
        BuildGoals(false, randomGoals);
        BuildGoals(true, fixedGoals);
        BuildChecklist();
        BuildSettings();
        ApplyPreferences();
        RefreshGoals();
        RefreshRewardState();

        tray = new NotifyIcon { Icon = Icon, Visible = true, Text = "Daydice" };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Daydice", null, delegate { Show(); WindowState = FormWindowState.Normal; Activate(); });
        menu.Items.Add(embedded ? "Hide Daydice" : "Exit Daydice", null, delegate { if(embedded)Hide();else{quitting = true; Close();} });
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += delegate { Show(); WindowState = FormWindowState.Normal; Activate(); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (!quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        };
        reminderTimer = new Timer { Interval = 5000 };
        reminderTimer.Tick += delegate { Deliver(); };
        reminderTimer.Start();
    }
    public void Shutdown() { quitting=true; Close(); Dispose(); }
    protected override void Dispose(bool disposing) {
        if(disposing){if(reminderTimer!=null)reminderTimer.Dispose();if(tray!=null)tray.Dispose();}
        base.Dispose(disposing);
    }
    FlowLayoutPanel NewTab(string title) {
        var page = new TabPage(title);
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(16) };
        panel.Paint += delegate(object sender, PaintEventArgs e) {
            PaintScene(e.Graphics, panel.ClientRectangle, prefs.Theme);
            if (panel.ClientSize.Width < 20 || panel.ClientSize.Height < 20) return;
            using (var glass = new SolidBrush(Color.FromArgb(180, 22, 11, 41)))
            using (var edge = new Pen(Color.FromArgb(110, 207, 169, 255))) {
                var card = new Rectangle(7, 7, Math.Min(515, panel.ClientSize.Width - 15), panel.ClientSize.Height - 15);
                e.Graphics.FillRectangle(glass, card);
                e.Graphics.DrawRectangle(edge, card);
            }
        };
        page.Controls.Add(panel);
        tabs.TabPages.Add(page);
        return panel;
    }
    static void LabelFor(FlowLayoutPanel panel, string text) {
        panel.Controls.Add(new Label { Text = text, AutoSize = true, Margin = new Padding(3,8,3,3) });
    }
    static GlassClock Clock(int hour) {
        return new GlassClock { Value = DateTime.Today.AddHours(hour), Width = 118 };
    }
    void BuildGoals(bool fixedTime, GlassListBox list) {
        var panel = NewTab(fixedTime ? "Clock Goblin" : "Roll the Dice");
        LabelFor(panel, "What is your goal?");
        var title = new GlassTextBox { MaxLength = 100, Width = 475 };
        panel.Controls.Add(title);
        var start = Clock(13);
        var end = Clock(22);
        var count = new GlassNumber { Minimum = 1, Maximum = 10, Value = 1, Width = 62 };
        var exact = new GlassTextBox { Width = 475, MaxLength = 90, Text = "13:00, 19:00" };
        if (fixedTime) {
            LabelFor(panel, "Exact times (24-hour HH:mm, separated by commas)");
            panel.Controls.Add(exact);
        } else {
            LabelFor(panel, "Start time / end time / reminders per day");
            var clocks = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent };
            clocks.Controls.Add(start); clocks.Controls.Add(end); clocks.Controls.Add(count);
            panel.Controls.Add(clocks);
        }
        var daily = new CheckBox { Text = "Repeat daily", AutoSize = true };
        panel.Controls.Add(daily);
        var add = new Button { Text = "Add goal to the pile", AutoSize = true };
        panel.Controls.Add(add);
        LabelFor(panel, "Your goals");
        panel.Controls.Add(list);
        var remove = new Button { Text = "Remove selected goal", AutoSize = true };
        panel.Controls.Add(remove);
        var slotInfo=new Label {AutoSize=true,MaximumSize=new Size(475,0),Text=scheduleMessage,Margin=new Padding(3,8,3,3)};
        scheduleLabels.Add(slotInfo);panel.Controls.Add(slotInfo);
        add.Click += delegate {
            try {
                var goal = new Goal { Title = title.Text.Trim(), Daily = daily.Checked, Fixed = fixedTime, Start = (int)start.Value.TimeOfDay.TotalMinutes, End = (int)end.Value.TimeOfDay.TotalMinutes, Count = (int)count.Value };
                if (goal.Title.Length == 0) throw new InvalidDataException("Give the goal a name.");
                if (fixedTime) goal.Times = ParseTimes(exact.Text);
                else if (goal.Start >= goal.End || goal.Count > goal.End - goal.Start + 1) throw new InvalidDataException("Choose a longer window or fewer reminders.");
                goal.Due = ReminderScheduler.Plan(goal, DateTime.Now, false, random, prefs.Goals, true);
                prefs.Goals.Add(goal);
                EnsureReminderEntries();
                Save();
                title.Clear();
                RefreshGoals();
            } catch (Exception error) { MessageBox.Show(this, error.Message, "Daydice"); }
        };
        remove.Click += delegate {
            var goals = prefs.Goals.Where(goal => goal.Fixed == fixedTime).ToList();
            if (list.SelectedIndex < 0) return;
            var removed=goals[list.SelectedIndex];prefs.Goals.Remove(removed);
            prefs.Reminders.RemoveAll(r=>r.GoalId==removed.Id&&!r.Completed&&r.Due>DateTime.Now);
            Save();
            RefreshGoals();
        };
    }
    bool EnsureReminderEntries(){
        bool changed=false;var ids=new HashSet<string>(prefs.Reminders.Select(e=>e.Id));
        foreach(var goal in prefs.Goals){
            if(String.IsNullOrEmpty(goal.Id)){goal.Id=Guid.NewGuid().ToString("N");changed=true;}
            foreach(var due in goal.Due){
                string id=goal.Id+"@"+due.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if(ids.Add(id)){prefs.Reminders.Add(new ReminderEntry{Id=id,GoalId=goal.Id,Title=goal.Title,Due=due});changed=true;}
            }
        }
        return changed;
    }
    void BuildChecklist(){var panel=NewTab("Check-offs +5");LabelFor(panel,"Complete a due reminder to earn 5 pet coins");panel.Controls.Add(checklist);panel.Controls.Add(checklistStatus);}
    public void RefreshRewardState(){
        bool active=rewardsActive!=null&&rewardsActive()&&awardReminder!=null;
        checklistStatus.Text=active?"Compass is active / 5 coins once per completed reminder.":"Activate Taskbar Compass to check off reminders and earn coins.";
        checklist.SetEntries(prefs.Reminders,active,delegate(string id){try{int amount=CompleteReminder(id);checklistStatus.Text=amount==5?"Checked off! +5 coins.":"Completion restored / this reminder was already rewarded.";}catch(Exception error){RefreshRewardState();checklistStatus.Text=error.Message;}});
    }
    public int CompleteReminder(string id){
        var entry=prefs.Reminders.SingleOrDefault(e=>e.Id==id);if(entry==null)throw new InvalidOperationException("That reminder no longer exists.");
        if(entry.Completed)return 0;
        if(rewardsActive==null||!rewardsActive()||awardReminder==null)throw new InvalidOperationException("Activate Taskbar Compass before checking off reminders for coins.");
        if(entry.Due>DateTime.Now)throw new InvalidOperationException("This reminder is not due yet.");
        int amount=awardReminder(id);
        entry.Completed=true;entry.CompletedAt=DateTime.Now;try{Save();}catch{entry.Completed=false;entry.CompletedAt=null;throw;}
        RefreshRewardState();return amount;
    }
    static int[] ParseTimes(string input) {
        var values = new List<int>();
        foreach (var entry in input.Split(',')) {
            DateTime time;
            if (!DateTime.TryParseExact(entry.Trim(), "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out time))
                throw new InvalidDataException("Use HH:mm for each time, for example 13:00, 19:00.");
            values.Add(time.Hour * 60 + time.Minute);
        }
        if (values.Count > 10) throw new InvalidDataException("Use up to 10 reminder times.");
        if(values.Distinct().Count()!=values.Count)throw new InvalidDataException("Each reminder needs a different minute. Remove the repeated time.");
        return values.OrderBy(value => value).ToArray();
    }
    static List<DateTime> Schedule(Goal goal, DateTime now, bool tomorrow, Random rng) {
        return ReminderScheduler.Plan(goal, now, tomorrow, rng, new Goal[0], true);
    }
    void BuildSettings() {
        var panel = NewTab("Gremlin Wardrobe");
        LabelFor(panel, "Dress up Daydice");
        var theme = new GlassCombo { Width = 220 };
        foreach(var name in new[] { "Goblin Garden", "Grape Mischief", "Midnight Snack" }) theme.Items.Add(name);
        theme.SelectedIndex = prefs.Theme;
        panel.Controls.Add(theme);
        var bird = new CheckBox { AutoSize = true, Text = "Summon penguin", Checked = prefs.Penguin };
        var plain = new CheckBox { AutoSize = true, Text = "Use plain reminder messages", Checked = prefs.Plain };
        panel.Controls.Add(bird);
        panel.Controls.Add(plain);
        var origin=new Button {AutoSize=true,Text="Project attribution"};
        origin.Click+=delegate{MessageBox.Show(this,ProjectOrigin.Notice,"Daydice project attribution");};
        panel.Controls.Add(origin);
        theme.SelectedIndexChanged += delegate { prefs.Theme = theme.SelectedIndex; ApplyPreferences(); Save(); };
        bird.CheckedChanged += delegate { prefs.Penguin = bird.Checked; ApplyPreferences(); Save(); };
        plain.CheckedChanged += delegate { prefs.Plain = plain.Checked; Save(); };
    }
    static Color[] Palette(int theme) {
        if (theme == 0) return new[] { Color.FromArgb(23, 28, 54), Color.FromArgb(50, 100, 91), Color.FromArgb(205, 255, 184) };
        if (theme == 2) return new[] { Color.FromArgb(15, 17, 38), Color.FromArgb(54, 55, 108), Color.FromArgb(170, 189, 255) };
        return new[] { Color.FromArgb(27, 13, 51), Color.FromArgb(104, 47, 144), Color.FromArgb(237, 178, 255) };
    }
    static void PaintScene(Graphics graphics, Rectangle bounds, int theme) {
        if (bounds.Width < 1 || bounds.Height < 1) return;
        Color[] colors = Palette(theme);
        using (var sky = new LinearGradientBrush(bounds, colors[0], colors[1], 24f)) graphics.FillRectangle(sky, bounds);
        var previousSmoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var stars = new Random(73);
        using (var light = new SolidBrush(Color.FromArgb(140, colors[2])))
        using (var orbit = new Pen(Color.FromArgb(110, colors[2]), 1.5f)) {
            for (int i = 0; i < 85; i++) {
                float x = bounds.Left + (float)stars.NextDouble() * bounds.Width;
                float y = bounds.Top + (float)stars.NextDouble() * bounds.Height;
                int size = i % 10 == 0 ? 4 : 2;
                graphics.FillEllipse(light, x, y, size, size);
            }
            float center = bounds.Left + bounds.Width * .83f;
            float horizon = bounds.Top + bounds.Height * .39f;
            float scale = Math.Min(bounds.Width, bounds.Height);
            if (scale > 100) {
                graphics.DrawEllipse(orbit, center - scale * .29f, horizon - scale * .18f, scale * .57f, scale * .44f);
                graphics.DrawEllipse(orbit, center - scale * .38f, horizon - scale * .28f, scale * .76f, scale * .64f);
                PaintDie(graphics, center, horizon, scale * .23f, -23, colors);
                PaintDie(graphics, center + scale * .14f, horizon + scale * .32f, scale * .14f, 20, colors);
            }
        }
        graphics.SmoothingMode = previousSmoothing;
    }
    static void PaintDie(Graphics graphics, float x, float y, float size, float angle, Color[] colors) {
        var state = graphics.Save();
        try {
            graphics.TranslateTransform(x, y);
            graphics.RotateTransform(angle);
            float half = size / 2;
            var square = new RectangleF(-half, -half, size, size);
            using (var face = new LinearGradientBrush(square, colors[2], colors[1], 55f))
            using (var border = new Pen(Color.FromArgb(215, colors[2]), 2f))
            using (var pip = new SolidBrush(colors[0])) {
                graphics.FillRectangle(face, square);
                graphics.DrawRectangle(border, square.X, square.Y, square.Width, square.Height);
                float dot = size * .14f;
                foreach (var position in new[] { new PointF(-.25f, -.25f), new PointF(.25f, -.25f), new PointF(0, 0), new PointF(-.25f, .25f), new PointF(.25f, .25f) })
                    graphics.FillEllipse(pip, position.X * size - dot / 2, position.Y * size - dot / 2, dot, dot);
            }
        } finally { graphics.Restore(state); }
    }
    void DrawTab(object sender, DrawItemEventArgs e) {
        var bounds = tabs.GetTabRect(e.Index);
        PaintScene(e.Graphics, bounds, prefs.Theme);
        bool selected = tabs.SelectedIndex == e.Index;
        using (var glass = new SolidBrush(selected ? Color.FromArgb(80, 227, 186, 255) : Color.FromArgb(130, 20, 9, 35)))
        using (var line = new Pen(Color.FromArgb(190, Palette(prefs.Theme)[2]), 2f)) {
            e.Graphics.FillRectangle(glass, bounds);
            if (selected) e.Graphics.DrawLine(line, bounds.Left + 2, bounds.Bottom - 2, bounds.Right - 2, bounds.Bottom - 2);
        }
        TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, Font, bounds, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (selected && tabs.Focused) e.DrawFocusRectangle();
    }
    void ApplyPreferences() {
        penguin.Visible = prefs.Penguin;
        BackColor = Palette(prefs.Theme)[0];
        foreach (TabPage page in tabs.TabPages) {
            page.BackColor = Palette(prefs.Theme)[0];
            page.ForeColor = Color.FromArgb(250, 237, 255);
            foreach (var button in page.Controls[0].Controls.OfType<Button>()) {
                button.FlatStyle = FlatStyle.Flat;
                button.BackColor = Color.FromArgb(48, 204, 164, 255);
                button.ForeColor = Color.FromArgb(250, 237, 255);
            }
        }
        Invalidate(true);
        RefreshGlassControls(this);
    }
    static void RefreshGlassControls(Control root) {
        foreach(Control child in root.Controls) {
            var glass=child as GlassHost;
            if(glass!=null)glass.RefreshGlass();
            else RefreshGlassControls(child);
        }
    }

    void RefreshGoals() {
        randomGoals.Items.Clear();
        fixedGoals.Items.Clear();
        foreach (var goal in prefs.Goals) {
            string repeat = goal.Daily ? "daily" : "one day";
            string summary = goal.Fixed ? string.Join(", ", goal.Times.Select(t => DateTime.Today.AddMinutes(t).ToShortTimeString())) :
                goal.Count + " reminder(s), " + DateTime.Today.AddMinutes(goal.Start).ToShortTimeString() + " to " + DateTime.Today.AddMinutes(goal.End).ToShortTimeString();
            (goal.Fixed ? fixedGoals : randomGoals).Items.Add(goal.Title + "  |  " + (goal.Due.Count == 0 ? "Schedule complete" : summary + "  |  " + repeat+"  |  Next: "+goal.Due.Min().ToString("MMM d, h:mm tt")));
        }
    }
    void Deliver() {
        DateTime now = DateTime.Now;
        bool changed = false;
        // After sleep/startup, several overdue reminders may be ready together.
        // Deliver at most one per local minute instead of stacking notifications.
        foreach (var goal in prefs.Goals) {
            var expired=goal.Due.Where(at=>at<=now.AddMinutes(-15)).ToList();
            if(expired.Count>0) {
                goal.Due.RemoveAll(at=>at<=now.AddMinutes(-15));changed=true;
                if(goal.Daily&&goal.Due.Count==0)renewalDates[goal]=expired.Max().Date.AddDays(1);
            }
        }
        if(lastNotificationMinute!=ReminderScheduler.Minute(now)) {
            var next=prefs.Goals.SelectMany(g=>g.Due.Where(at=>at<=now).Select(at=>new {Goal=g,At=at})).OrderBy(x=>x.At).FirstOrDefault();
            if(next!=null) {
                var messages = new[] { "The reminder gremlin has spoken.", "Your quest has spawned.", "Psst. The task pile demands tribute." };
                tray.ShowBalloonTip(10000,next.Goal.Title,prefs.Plain?"Your Daydice reminder":messages[random.Next(messages.Length)],ToolTipIcon.Info);
                next.Goal.Due.Remove(next.At);lastNotificationMinute=ReminderScheduler.Minute(now);prefs.LastNotificationMinute=lastNotificationMinute;changed=true;
                if(next.Goal.Daily&&next.Goal.Due.Count==0)renewalDates[next.Goal]=next.At.Date.AddDays(1);
            }
        }
        if(now>=retrySchedulingAt) {
            bool retry=false;
            foreach(var goal in prefs.Goals.Where(g=>g.Daily&&g.Due.Count==0).OrderByDescending(g=>g.Fixed)) {
                try {
                    DateTime earliest;
                    bool nextDay=renewalDates.TryGetValue(goal,out earliest)&&earliest>now.Date;
                    goal.Due=ReminderScheduler.Plan(goal,now,nextDay,random,prefs.Goals,false);renewalDates.Remove(goal);changed=true;
                } catch(InvalidDataException error) {
                    retry=true;scheduleMessage=error.Message;
                }
            }
            retrySchedulingAt=retry?now.AddMinutes(1):DateTime.MinValue;
            foreach(var label in scheduleLabels)label.Text=scheduleMessage;
        }
        if(EnsureReminderEntries())changed=true;
        if (changed) { Save(); RefreshGoals(); }
        RefreshRewardState();
    }
    void Save() {
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough))
            using(var writer=new StreamWriter(stream)){writer.Write(json.Serialize(prefs));writer.Flush();stream.Flush(true);}
            if(File.Exists(file))File.Replace(temp,file,file+".bak");else File.Move(temp,file);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    [STAThread]
    static void Main(string[] args) {
        if (args.Contains("--glass-test")) {
            Application.EnableVisualStyles();
            try {
                using(var form = new Daydice(args[Array.IndexOf(args,"--glass-test")+1])) {
                    form.CreateControl();
                    int count=CheckGlass(form);
                    if(count!=10)throw new InvalidOperationException("Expected 10 glass controls; got "+count);
                    var field=new GlassTextBox { Text="Typing preserved", MaxLength=100 };
                    if(field.Text!="Typing preserved")throw new InvalidOperationException("Text input failed");
                    field.Clear();if(field.Text.Length!=0)throw new InvalidOperationException("Clear failed");
                    var list=new GlassListBox();list.Items.Add("Test goal");list.SelectedIndex=0;
                    if(list.SelectedIndex!=0)throw new InvalidOperationException("Selection failed");
                    var clock=Clock(13);if(clock.Value.Hour!=13)throw new InvalidOperationException("Clock failed");
                    var number=new GlassNumber { Value=4 };if(number.Value!=4)throw new InvalidOperationException("Count failed");
                    File.WriteAllText(args[Array.IndexOf(args,"--glass-test")+1]+".result","PASS: all 9 white-box replacements construct; text, clear, list selection, clock and count checks passed.");
                }
            } catch(Exception error) {
                File.WriteAllText(args[Array.IndexOf(args,"--glass-test")+1]+".result",error.ToString());Environment.ExitCode=1;
            }
            return;
        }
        if (args.Contains("--self-test")) {
            var now = new DateTime(2026, 12, 11, 12, 0, 0);
            var fixedTimes = Schedule(new Goal { Fixed = true, Times = ParseTimes("13:00, 19:00") }, now, false, new Random(1));
            var mixed = Schedule(new Goal { Start = 780, End = 1320, Count = 4 }, now, false, new Random(1));
            Environment.ExitCode = fixedTimes.Count == 2 && fixedTimes[1].Hour == 19 && mixed.Distinct().Count() == 4 ? 0 : 1;
            return;
        }
        Application.EnableVisualStyles();
        try {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DaydiceNative");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "goals.json");
            try { if (!File.Exists(file)) File.WriteAllText(file, "{\"Goals\":[]}"); }
            catch (UnauthorizedAccessException) { file = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "Daydice-goals.json"); }
            Application.Run(new Daydice(file));
        } catch (Exception error) {
            MessageBox.Show(error.Message, "Daydice could not start");
            Environment.ExitCode = 1;
        }
    }
    static int CheckGlass(Control root) {
        int count=0;
        foreach(Control child in root.Controls) {
            if(child is GlassHost){count++;continue;}
            if(child is TextBox || child is ListBox || child is NumericUpDown || child is DateTimePicker || child is ComboBox)
                throw new InvalidOperationException("An opaque native input remains: "+child.GetType().Name);
            count+=CheckGlass(child);
        }
        return count;
    }
}

