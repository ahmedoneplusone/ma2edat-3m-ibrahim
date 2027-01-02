package trial;

import android.app.Activity; import android.os.Bundle; import android.util.Log;
import maeda.FakeGames; import maeda.MaedaBackup;

public class Main extends Activity {
    static final String T = "MTRIAL"; int bad, good;
    @Override protected void onCreate(Bundle b) { super.onCreate(b); String what = getIntent().getStringExtra("do"); MaedaBackup.start(this);
        new Thread(() -> { try { run(what == null ? "fake" : what); } catch (Throwable e) { Log.e(T, "died", e); bad++; } Log.i(T, "END " + what + " good " + good + " bad " + bad); }).start(); }
    String hear(int seconds) throws Exception { for (int i = 0; i < seconds * 20; i++) { String n = MaedaBackup.next(); if (!n.isEmpty()) { Log.i(T, "news " + (n.length() > 120 ? n.substring(0, 120) + "..." : n)); return n; } Thread.sleep(50); } Log.i(T, "news (nothing in " + seconds + " s)"); return ""; }
    void want(String name, String... news) throws Exception { boolean ok = true; for (String w : news) { String n = hear(20); ok &= n.equals(w) || w.endsWith("*") && n.startsWith(w.substring(0, w.length() - 1)); } check(name, ok); }
    void check(String name, boolean ok) { if (ok) good++; else bad++; Log.i(T, (ok ? "PASS " : "FAIL ") + name); }

    void run(String what) throws Exception {
        switch (what) {
            case "fake": fake(); break;
            case "signin": MaedaBackup.games(); want("not signed in is said, and nothing breaks", "0|out|*"); break;
            case "tap": MaedaBackup.signIn(); hear(25); break;
            case "phone1":
                MaedaBackup.sync(false, 1, "", "{\"a\":1}", "l", 1); want("phone: an empty place takes the copy", "1|kept|*");
                MaedaBackup.sync(false, 2, "{\"a\":1}", "{\"a\":2,\"s\":\"مائدة\"}", "l", 1); want("phone: the copy it knows is replaced at once", "2|kept|*");
                MaedaBackup.sync(false, 3, "", "{\"a\":3}", "l", 1); want("phone: a copy the game has not seen is shown first", "3|found|{\"a\":2,\"s\":\"مائدة\"}", "3|open|");
                MaedaBackup.write(false, 3, "{\"a\":5}", "l", 1); want("phone: and then the joined one is kept", "3|kept|*");
                MaedaBackup.sync(false, 4, "x", "{\"a\":5}", "l", 1); want("phone: the same copy is not written again", "4|kept|*");
                break;
            case "daily1": getSharedPreferences("trial.maeda.v2.playerprefs", 0).edit().putInt("maeda.coins", 4321).putString("maeda.paid", "GPA-1:1050").commit(); getSharedPreferences("other", 0).edit().putInt("x", 1).commit();
                new java.io.FileOutputStream(new java.io.File(getNoBackupFilesDir(), "maeda-install")).close(); check("daily: a save is written", true); break;
            case "daily2": android.content.SharedPreferences p = getSharedPreferences("trial.maeda.v2.playerprefs", 0);
                check("daily: the save is back before the first start", p.getInt("maeda.coins", 0) == 4321 && "GPA-1:1050".equals(p.getString("maeda.paid", "")));
                check("daily: and nothing else came with it", getSharedPreferences("other", 0).getInt("x", 0) == 0); check("daily: the install's mark did not come, so it gets a name of its own", !new java.io.File(getNoBackupFilesDir(), "maeda-install").exists()); break;
            case "phone2": MaedaBackup.sync(false, 1, "", "{\"new\":1}", "l", 1); want("phone: after the reinstall the old copy is there", "1|found|{\"a\":5}", "1|open|"); break;
        }
    }

    void fake() throws Exception {
        FakeGames g = new FakeGames(); g.plug();
        MaedaBackup.sync(true, 1, "", "A", "يوم 3", 3); want("games: an empty drawer takes the copy", "1|kept|"); check("   with its label", g.server.equals("A") && g.commits == 1 && "يوم 3".equals(g.lastDescription) && g.lastDay == 3);
        MaedaBackup.sync(true, 2, "A", "B", "l", 3); want("games: the copy it knows is replaced at once", "2|kept|"); check("   written", g.server.equals("B"));
        MaedaBackup.sync(true, 3, "B", "B", "l", 3); want("games: the same copy is not written again", "3|kept|"); check("   closed", g.commits == 2 && g.discards == 1);
        g.server = "OTHER"; MaedaBackup.sync(true, 4, "B", "C", "l", 3); want("games: another phone's copy is shown first", "4|found|OTHER", "4|open|"); check("   nothing written yet", g.server.equals("OTHER"));
        MaedaBackup.write(true, 4, "C+OTHER", "l", 3); want("games: and then the joined one is kept", "4|kept|"); check("   written", g.server.equals("C+OTHER"));
        g.server = "S"; g.conflicts.add("H"); MaedaBackup.sync(true, 5, "S", "N", "l", 3); want("games: two phones saved apart: both are shown", "5|found|S", "5|found|H", "5|open|");
        MaedaBackup.write(true, 5, "S+H+N", "l", 3); want("games: settled with the joined one", "5|kept|"); check("   written", g.server.equals("S+H+N") && g.resolves == 1);
        g.server = "S"; g.conflicts.add("H1"); g.conflicts.add("H2"); MaedaBackup.sync(true, 6, "S", "N", "l", 3); want("games: a conflict", "6|found|S", "6|found|H1", "6|open|");
        MaedaBackup.write(true, 6, "S+H1", "l", 3); want("games: and another behind it", "6|found|S+H1", "6|found|H2", "6|open|"); MaedaBackup.write(true, 6, "S+H1+H2", "l", 3); want("games: both settled", "6|kept|"); check("   written", g.server.equals("S+H1+H2"));
        g.fail = new java.io.IOException("offline"); MaedaBackup.sync(true, 7, "", "Z", "l", 3); want("games: no answer from Google is said", "7|failed|*"); g.fail = null;
        g.failCommit = true; MaedaBackup.sync(true, 8, "S+H1+H2", "Z", "l", 3); want("games: a copy that was not written is said", "8|failed|*"); g.failCommit = false; check("   and the old one is still there", g.server.equals("S+H1+H2"));
        MaedaBackup.sync(true, 9, "", "Z", "l", 3); want("games: open", "9|found|S+H1+H2", "9|open|"); int d = g.discards; MaedaBackup.leave(9); Thread.sleep(300); check("games: left alone, it is closed", g.discards == d + 1); MaedaBackup.write(true, 9, "Z", "l", 3); want("games: and takes no answer after that", "9|failed|not open");
        for (int i = 0; i < 15; i++) g.conflicts.add("H" + i);
        MaedaBackup.sync(true, 10, "", "Z", "l", 3); int rounds = 0; String n; while (!(n = hear(5)).startsWith("10|failed") && !n.isEmpty() && rounds < 30) if (n.startsWith("10|open")) { rounds++; MaedaBackup.write(true, 10, "Z", "l", 3); }
        check("games: conflicts without end stop after ten", n.startsWith("10|failed") && rounds == 10);
        FakeGames.unplug();
    }
}
