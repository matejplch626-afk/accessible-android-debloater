using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace Aad {
internal static partial class Tests {
    static void Reliability() {
        var failures = new List<string>();
        Action<bool,string> expect = (ok, name) => {
            if (ok) Check(true, name);
            else failures.Add(name);
        };
        Files.Root = Fresh();
        var f = new Fake(Ordinary, Game);
        var e = new Engine(f, db);
        var s = View(e);
        f.After = _ => f.DefaultVoice = Game;
        var r = Batch(e, s, new[]{Ordinary, Game});
        expect(r.Skipped == 1 && f.Writes.SequenceEqual(new[]{"pm uninstall -k --user 0 " + Ordinary}),
            "recheck the selected voice between two Android 16 removals");

        Files.Root = Fresh();
        f = new Fake(Ordinary, Game) { Api = "37", Release = "17" };
        e = new Engine(f, db);
        s = View(e);
        f.After = _ => f.Override = c => c == "pm list packages -d --user 0" ? new Result(0,"") : null;
        r = Batch(e, s, new[]{Ordinary, Game});
        string entry;
        expect(r.Problem != "" && f.Writes.Count == 1 && r.Disabled == 0 &&
               new Journal(s.Device, db).Items.TryGetValue(Ordinary, out entry) && entry == "P0",
            "missing disabled row after write stops the batch and preserves pending recovery");
        f.After = null;
        f.Override = null;
        r = Batch(e, View(e), new[]{Ordinary}, true);
        expect(r.Restored == 1 && !f.Disabled.Contains(Ordinary), "recovery after incomplete verification");

        Files.Root = Fresh();
        f = new Fake(Ordinary);
        e = new Engine(f, db);
        s = View(e);
        f.FakeSuccess.Add(Ordinary);
        f.After = _ => f.Override = c => c == "pm list packages --user 0" ? new Result(0,"package:android") : null;
        r = Batch(e, s, new[]{Ordinary});
        expect(r.Removed == 0 && r.Problem != "" && new Journal(s.Device, db).Items.ContainsKey(Ordinary),
            "truncated installed list cannot falsely confirm removal");

        foreach (var malformed in new[]{
            "package:android uid:1000\npackage:"+Game+" uid:10123\npackage:"+Game+" uid:10124",
            "package:android uid:1000\npackage:"+Game+" uid:10123"
        }) {
            f = new Fake(Game);
            f.Override = c => c == "pm list packages -U --user 0" ? new Result(0, malformed) : null;
            bool rejected = false;
            try { View(new Engine(f, db)); } catch (PhoneError) { rejected = true; }
            expect(rejected && f.Writes.Count == 0, "block inconsistent or duplicate package rows at scan ("+malformed.Length+")");
        }

        foreach (string flag in new[]{"hidden","suspended","instant","quarantined"}) {
            Files.Root = Fresh();
            f = new Fake(Game);
            e = new Engine(f, db);
            s = View(e);
            f.Override = c => c == "dumpsys package "+Game ?
                new Result(0,"Package ["+Game+"] (id):\n flags=[ SYSTEM ]\n User 0: installed=true enabled=0 "+flag+"=true") : null;
            r = Batch(e, s, s.Offered);
            expect(r.Skipped == 1 && f.Writes.Count == 0, "respect "+flag+" after enabled field");
        }

        Files.Root = Fresh();
        f = new Fake(Ordinary, Game);
        e = new Engine(f, db);
        s = View(e);
        using (var window = new MainForm(e)) {
            window.Fill(s, false);
            window.list.Items[0].Checked = true;
            string path = Path.Combine(Files.Root, "obnova", s.Device.Key + ".txt");
            Files.Atomic(path, Ordinary+" D0\r\n"+Ordinary+" R1");
            bool rejected = false;
            try { window.Fill(s, true); } catch (Exception ex) { rejected = ex is PhoneError; }
            expect(rejected && window.list.Items.Count == 2 && window.list.Items[0].Checked &&
                window.list.AccessibleName.Contains((Ui.Locale=="cs-CZ"?"odebrání":"removal")), "corrupt recovery list keeps current selection and mode");
            r = Batch(e, s, s.Offered);
            expect(r.Problem.Contains((Ui.Locale=="cs-CZ"?"poškozen":"damaged")) && f.Writes.Count == 0 && File.ReadAllText(path) == Ordinary+" D0\r\n"+Ordinary+" R1",
                "duplicate journal entries produce a clear error without writes");
        }
        Files.Root = Fresh();
        f = new Fake(Ordinary, Game);
        e = new Engine(f, db);
        s = View(e);
        r = Batch(e, s, new[]{Ordinary});
        expect(r.Log.ToString().Contains(db.Names[Ordinary]) && r.Log.ToString().Contains(Ordinary),
            "report includes the localised name and exact package identifier");

        Files.Root = Fresh();
        f = new Fake(Ordinary, Game) { Api = "37", Release = "17" };
        e = new Engine(f, db);
        s = View(e);
        using (var window = new MainForm(e)) {
            // Exercise the real WinForms countdown and cancel path in this test process.
            IntPtr formHandle = window.Handle;
            IntPtr listHandle = window.list.Handle;
            window.Fill(s, false);
            var row = window.list.Items[1];
            row.Selected = true;
            row.Focused = true;
            row.Checked = true;
            Application.DoEvents();
            var status = Children(window).OfType<TextBox>().Single();
            var run = window.Change(true);
            bool warned = status.Text.Contains((Ui.Locale=="cs-CZ"?"nezaškrtnut":"unchecked")) && status.Text.Contains("Escape");
            window.CancelBatch();
            var clock = Stopwatch.StartNew();
            while (!run.IsCompleted && clock.ElapsedMilliseconds < 3000) {
                Application.DoEvents();
                Thread.Sleep(5);
            }
            expect(warned, "Alt+D countdown warns about unchecked items");
            expect(run.IsCompleted && !run.IsFaulted && f.Writes.Count == 0 &&
                status.Text.Contains((Ui.Locale=="cs-CZ"?"zrušena":"Cancelled")) && !Directory.Exists(Files.Root),
                "countdown cancellation makes no changes or journal");
            expect(row.Checked && row.Selected && window.list.Enabled && window.list.FocusedItem == row &&
                Children(window).OfType<Button>().Any(b => b.Text == Ui.DisableChecked && b.Enabled),
                "cancellation keeps the selected row and checkbox for keyboard users");
        }
        if (failures.Count != 0) throw new Exception(string.Join(Environment.NewLine, failures));
    }
}
}
