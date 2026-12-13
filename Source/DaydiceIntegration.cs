// Project origin: DAYDICE-COMPASS-6F7291B0-47C8-42D8-A893-44A836A25D52; user-directed project, ChatGPT-assisted. Preserve attribution.
using System;
using System.IO;
using System.Windows.Forms;

namespace CompassBar {
static class DaydiceIntegration {
    static global::Daydice window;
    static PetWallet rewardWallet;static Func<bool> rewardActive;static Action rewardChanged;
    public static bool IsRunning { get { return window!=null&&!window.IsDisposed; } }
    internal static global::Daydice Window { get { return window; } }
    public static void Start() {
        if(IsRunning)return;
        string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DaydiceNative");
        Directory.CreateDirectory(folder);
        StartWithFile(Path.Combine(folder,"goals.json"));
    }
    internal static void StartWithFile(string path) {
        if(IsRunning)return;
        // The standalone and embedded editions intentionally share the existing format/path.
        window=new global::Daydice(path,true,RewardsAvailable,Award);
    }
    static bool RewardsAvailable(){return rewardWallet!=null&&rewardActive!=null&&rewardActive();}
    static int Award(string id){if(!RewardsAvailable())throw new InvalidOperationException("Activate Taskbar Compass to earn coins.");int amount=rewardWallet.GrantReminderReward(id);if(rewardChanged!=null)rewardChanged();return amount;}
    internal static void AttachRewards(PetWallet wallet,Func<bool> active,Action changed){rewardWallet=wallet;rewardActive=active;rewardChanged=changed;if(IsRunning)window.RefreshRewardState();}
    internal static void DetachRewards(PetWallet wallet){if(Object.ReferenceEquals(wallet,rewardWallet)){rewardWallet=null;rewardActive=null;rewardChanged=null;if(IsRunning)window.RefreshRewardState();}}
    public static void Open() {
        try {
            Start();window.Show();window.WindowState=FormWindowState.Normal;window.Activate();
        } catch(Exception error) {
            MessageBox.Show("Could not open Daydice.\n"+error.Message,"Taskbar Compass");
        }
    }
    public static void StartSafely() {
        try{Start();}catch(Exception error){MessageBox.Show("Daydice reminders could not start.\n"+error.Message,"Taskbar Compass");}
    }
    public static void Stop() {
        if(window!=null){window.Shutdown();window=null;}
        rewardWallet=null;rewardActive=null;rewardChanged=null;
    }
}
}
