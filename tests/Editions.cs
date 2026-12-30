using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Aad {
internal static partial class Tests {
    // Both test processes use the same synthetic hardware and a private build directory.
    // Neither process connects to ADB or reads the Windows user's live recovery files.
    static int Exchange(string step, string id) {
        Guid run = Guid.ParseExact(id, "N");
        Files.Root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "..", "exchange", run.ToString("N")));
        var fake = new Fake(Game,Ordinary,AdCenter.Opos);
        fake.Add(Office,false);
        fake.Explicit.Add(AdCenter.Opos);
        var engine = new Engine(fake,db);
        if (step == "--write-demo") {
            if (Directory.Exists(Files.Root)) throw new IOException("Test profile already exists");
            fake.FailDelete.Add(Game);
            var result = Batch(engine, View(engine), new[]{Game,Ordinary,AdCenter.Opos});
            var ms=engine.Batch(View(engine),new[]{Office},false,System.Threading.CancellationToken.None,_=>{},false,true,true);
            Check(result.Removed == 1 && result.Disabled == 2 && fake.Disabled.Contains(AdCenter.Opos)&&ms.Disabled==1&&fake.Disabled.Contains(Office), Ui.Locale + " wrote both types of change including Microsoft");
            var store=new DataStore(Files.Root);
            store.Install(new DataSetInfo(future,UpdatedData(store.Builtin)));
            store.Weekly=true;
        } else {
            fake.Removed.Add(Ordinary);
            fake.Disabled.Add(Game);
            fake.Disabled.Add(AdCenter.Opos);
            fake.Disabled.Add(Office);
            fake.Api = "37"; fake.Release = "17";
            var store=new DataStore(Files.Root);
            Check(store.Weekly&&store.Current.Rules.Withheld.SetEquals(new[]{Game,Office}),Ui.Locale+" verified shared database update");
            var radio=new TestRadio(fake);
            engine=new Engine(radio,store.Current.Rules);
            engine.Connect(radio.Host);
            var view = View(engine);
            var entries = new Journal(view.Device,db);
            var result = Batch(engine,view,entries.Items.Keys,true);
            Check(result.Restored == 4 && fake.Disabled.Count == 0 && fake.Removed.Count == 0 &&
                fake.Writes.Contains("pm default-state --user 0 "+Office)&&
                fake.Writes.Contains("pm enable --user 0 "+AdCenter.Opos)&&
                new Journal(view.Device,db).Items.Count == 0, Ui.Locale + " restored the other edition's changes");
        }
        return 0;
    }

    static void Editions() {
        bool english = Ui.Locale == "en-US";
        string title = "Accessible Android Debloater";
        var product = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(Program).Assembly.Location);
        string help = Files.Load("help");
        string authors = english ? "Matej Plch and Codex" : "Matěj Plch a Codex";
        Check(product.ProductName == title && product.FileDescription == title &&
            product.CompanyName == authors && help.Contains(authors), "product, file metadata and F1 author credits");
        Check(help.StartsWith(title) && help.Contains("AAD.exe") &&
            help.Contains(english ? "English guide" : "Česká příručka"), "edition-specific F1 help");
        Check(new[]{"Alt+B","Alt+N","Alt+L","Alt+V","Alt+D","Alt+P","Alt+U","Alt+O","Alt+J","Ctrl+A","Ctrl+U","F1","F2","F5","Escape"}
            .All(key => help.Contains(key)), "keyboard reference");
        string profile = Fresh();
        Check(Files.DataFolder(profile) == Path.Combine(profile,"AAD"), "new shared AAD profile");
        string previous = Path.Combine(profile,"AndroidCisticka");
        Directory.CreateDirectory(previous);
        Check(Files.DataFolder(profile) == previous, "existing recovery and platform tools profile");
        Files.Root = Fresh();
        var phone = new Fake(Ordinary, Game);
        var engine = new Engine(phone, db);
        using (var window = new MainForm(engine)) {
            Check(window.Text.StartsWith(title) && Ui.Intro.Contains(english ? "Unlock" : "Odemkněte"), "localised startup");
            for (int mode = 0; mode < 3; mode++) {
                if (mode == 1) {phone.Api = "37";phone.Release = "17";}
                window.Fill(View(engine), mode == 2);
                var shortcuts = Children(window).OfType<Button>().Select(b => b.Text)
                    .Where(t => t.Contains("&")).Select(t => Char.ToUpperInvariant(t[t.IndexOf('&')+1])).OrderBy(c=>c);
                Check(new string(shortcuts.ToArray()) == "ABDEJMNOPRSUVWX", "unique Alt shortcuts, mode " + mode);
            }
        }
        using (var driver = new DriverForm()) {
            Check(driver.Text == (english ? "Android USB drivers" : "Ovladače USB pro Android") &&
                Children(driver).OfType<Button>().Any(b => b.Text == (english ? "&Find driver" : "&Vyhledat ovladač")),
                "localised driver assistant");
        }
        Check(db.Names[AdCenter.Opos] == (english ? "OPPO and realme advertising service" : "Reklamní služba OPPO a Realme")
            && db.DistinctIds == 5440 && db.Names.Count > 1000 && db.Optional.Count > 41, "translated app labels and reviewed eligibility");
        Check(db.Names.Values.All(n => !String.IsNullOrWhiteSpace(n) && (!english || n.All(c => c < 128 || c == '•'))),
            "app names in the selected language");
        var noPhone = new Fake {Invisible=true};
        string message = "";
        try {View(new Engine(noPhone,db));} catch(PhoneError error){message=error.Message;}
        Check(message.StartsWith(english ? "No phone detected" : "Telefon nevidím") &&
            message.Contains("Alt+U"), "localized USB error and recovery shortcut");
        File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"catalogue.txt"),
            db.Names.Keys.OrderBy(p=>p,StringComparer.Ordinal).Select(p => p + "|" + db.Optional.Contains(p) + "|" + db.ReviewOnly.Contains(p) + "|" + db.Browsers.Contains(p)));
    }
}
}
