using System;
using System.IO;
using System.Windows.Forms;
namespace Aad {
internal static class UiSample {
    [STAThread] public static void Main(){
        System.Threading.Thread.CurrentThread.CurrentUICulture=System.Globalization.CultureInfo.GetCultureInfo(Ui.Locale);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Files.Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sandbox","demo-"+Guid.NewGuid().ToString("N"));
        var fake=Example();
        var eng=new Engine(fake,new Catalog());
        var window=new MainForm(eng){Text=(Ui.Locale=="cs-CZ"?"Accessible Android Debloater • simulace bez telefonu":"Accessible Android Debloater • simulation without a phone")};
        window.Shown+=(s,e)=>{Populate(eng,window);};
        Application.Run(window);
    }
    internal static void Populate(Engine eng,MainForm window){
        var s1=eng.Inspect(System.Threading.CancellationToken.None,_=>{});
        new Journal(s1.Device,eng.Db).Set("com.microsoft.office.word","D0");
        window.Fill(s1,false);
    }
    internal static Fake Example(){
        var fake=new Fake("com.microsoft.skydrive","com.microsoft.office.outlook","com.king.candycrushsaga","com.heytap.market","com.opos.ads","com.oplus.games","com.nearme.gamecenter","com.samsung.android.app.talkback","org.test.synth","com.coloros.video","com.nearme.statistics.rom");
        fake.Api="36";fake.Release="16";
        fake.Add("org.example.myapp",false);fake.Add("org.example.inactive",false);fake.Disabled.Add("org.example.inactive");
        fake.Add("com.microsoft.office.word");fake.Disabled.Add("com.microsoft.office.word");
        fake.Override=c=>c.Contains("category.LAUNCHER")?new Result(0,"com.coloros.video/.Video"):null;
        fake.Vendor="Xiaomi";fake.Model=Ui.Locale=="cs-CZ"?"(ukázka)":"(demo)";fake.Add(XiaomiAds.Global);fake.Add("com.miui.securitycenter");
        fake.FailOff.Add("com.heytap.market");
        return fake;
    }
}
}
