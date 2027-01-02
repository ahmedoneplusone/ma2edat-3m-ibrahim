package maeda;

import android.app.Activity;

import com.google.android.gms.auth.blockstore.Blockstore;
import com.google.android.gms.auth.blockstore.RetrieveBytesRequest;
import com.google.android.gms.auth.blockstore.RetrieveBytesResponse;
import com.google.android.gms.auth.blockstore.StoreBytesData;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.PlayGamesSdk;
import com.google.android.gms.games.SnapshotsClient;
import com.google.android.gms.games.snapshot.Snapshot;
import com.google.android.gms.games.snapshot.SnapshotContents;
import com.google.android.gms.games.snapshot.SnapshotMetadataChange;
import com.google.android.gms.tasks.Task;

import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.util.Collections;
import java.util.HashMap;
import java.util.Map;
import java.util.concurrent.ConcurrentLinkedQueue;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.zip.GZIPInputStream;
import java.util.zip.GZIPOutputStream;

/**
 * The two places where Google keeps a copy of the player's progress on Android. GoogleSave.cs decides everything; this
 * file only carries the copy there and back.
 *
 *   games   Google Play Games saved games: in the player's Google account, for every phone he signs in on.
 *   phone   Google Block Store: kept by the phone itself when the game is deleted, with no sign-in, and sent along
 *           with the phone's own backup. One piece of 4 KB, so the copy is zipped: a finished game with 200 bought
 *           packs is 3.5 KB, and the whole market costs three packs.
 *
 * Both go the same way. sync() opens the copy that is there. If it is the one the game has seen already, the new one
 * takes its place at once, also while the game is in the background and its own code is asleep. If it is another one,
 * from another phone or from before a reinstall, the game hears "found" and "open", joins the two, and answers with
 * write(). Nothing is ever written over a copy that the game has not read.
 *
 * Google answers on its own threads, so every answer waits in a queue that the game empties with next():
 * "number|what|text", the number being the one the game gave to that sync.
 */
public final class MaedaBackup {
    private static final String NAME = "maeda_progress_v1";
    private static final int ROUNDS = 10;       // a conflict that is settled can meet the next one

    private static final ConcurrentLinkedQueue<String> NEWS = new ConcurrentLinkedQueue<>();
    private static final ExecutorService WORK = Executors.newSingleThreadExecutor();
    private static final Map<Integer, Held> HELD = new HashMap<>();        // only touched on WORK

    private static Activity activity;
    /** The one door to saved games; the tests put their own in. */
    static SnapshotsClient snapshots;

    private MaedaBackup() { }

    /** A copy that is open and waits for the game's answer. */
    private static final class Held {
        Snapshot snapshot;                              // games, no conflict
        SnapshotsClient.SnapshotConflict conflict;      // games, two phones saved apart
        int round;
    }

    // ------------------------------------------------------------------ what the game calls

    public static void start(Activity a) { activity = a; }

    /** Empty when there is nothing new. */
    public static String next() { String n = NEWS.poll(); return n == null ? "" : n; }

    /** Google Play Games: signs in by itself where the player has used it before. Says "in" with the player's id, or "out". */
    public static void games() {
        try {
            PlayGamesSdk.initialize(activity.getApplicationContext());
            PlayGames.getGamesSignInClient(activity).isAuthenticated().addOnCompleteListener(WORK, t -> who(t.isSuccessful() && t.getResult().isAuthenticated()));
        } catch (RuntimeException e) { say(0, "out", e.toString()); }
    }

    /** The player asked for it: Google shows its own page. */
    public static void signIn() {
        try {
            PlayGames.getGamesSignInClient(activity).signIn().addOnCompleteListener(WORK, t -> who(t.isSuccessful() && t.getResult().isAuthenticated()));
        } catch (RuntimeException e) { say(0, "out", e.toString()); }
    }

    public static void sync(boolean games, int number, String seen, String copy, String label, long day) {
        WORK.execute(() -> guarded(number, () -> {
            if (games) client().open(NAME, true, SnapshotsClient.RESOLUTION_POLICY_MANUAL)
                    .addOnCompleteListener(WORK, t -> guarded(number, () -> opened(number, t, 0, seen, copy, label, day)));
            else Blockstore.getClient(activity).retrieveBytes(new RetrieveBytesRequest.Builder().setKeys(Collections.singletonList(NAME)).build())
                    .addOnCompleteListener(WORK, t -> guarded(number, () -> phoneRead(number, t, seen, copy)));
        }));
    }

    /** The answer to "open": what the game made of its own progress and of what was found. */
    public static void write(boolean games, int number, String copy, String label, long day) {
        WORK.execute(() -> guarded(number, () -> {
            if (!games) { phoneWrite(number, copy); return; }
            Held h = HELD.remove(number);
            if (h == null) { say(number, "failed", "not open"); return; }
            if (h.conflict == null) { commit(number, h.snapshot, copy, label, day); return; }
            SnapshotContents contents = h.conflict.getResolutionSnapshotContents();
            contents.writeBytes(copy.getBytes(StandardCharsets.UTF_8));
            client().resolveConflict(h.conflict.getConflictId(), h.conflict.getSnapshot().getMetadata().getSnapshotId(), change(label, day), contents)
                    .addOnCompleteListener(WORK, t -> guarded(number, () -> opened(number, t, h.round + 1, null, copy, label, day)));
        }));
    }

    /** The game does not want this one any more: the switch was turned off, or the answer came too late. */
    public static void leave(int number) {
        WORK.execute(() -> guarded(number, () -> {
            Held h = HELD.remove(number);
            if (h != null && h.snapshot != null) client().discardAndClose(h.snapshot);
        }));
    }

    // ------------------------------------------------------------------ saved games

    private static SnapshotsClient client() { return snapshots != null ? snapshots : PlayGames.getSnapshotsClient(activity); }

    private static void who(boolean in) {
        if (!in) { say(0, "out", ""); return; }
        PlayGames.getPlayersClient(activity).getCurrentPlayerId().addOnCompleteListener(WORK, t -> {
            if (t.isSuccessful() && t.getResult() != null) say(0, "in", t.getResult()); else say(0, "out", why(t));
        });
    }

    /** seen is null when a conflict was just settled: the copy is the joined one, and is written once more to be sure and to close it. */
    private static void opened(int number, Task<SnapshotsClient.DataOrConflict<Snapshot>> t, int round, String seen, String copy, String label, long day) throws IOException {
        if (!t.isSuccessful()) { say(number, "failed", why(t)); return; }
        SnapshotsClient.DataOrConflict<Snapshot> result = t.getResult();
        Held h = new Held(); h.round = round;
        if (result.isConflict()) {
            if (round >= ROUNDS) { say(number, "failed", "conflict without end"); return; }
            h.conflict = result.getConflict();
            String server = text(h.conflict.getSnapshot()), here = text(h.conflict.getConflictingSnapshot());
            HELD.put(number, h);
            say(number, "found", server);
            say(number, "found", here);
            say(number, "open", "");
            return;
        }
        h.snapshot = result.getData();
        if (seen == null) { commit(number, h.snapshot, copy, label, day); return; }
        String there = text(h.snapshot);
        if (there.equals(copy)) { client().discardAndClose(h.snapshot); say(number, "kept", ""); return; }
        if (there.equals(seen)) { commit(number, h.snapshot, copy, label, day); return; }
        HELD.put(number, h);
        say(number, "found", there);
        say(number, "open", "");
    }

    private static void commit(int number, Snapshot snapshot, String copy, String label, long day) {
        if (!snapshot.getSnapshotContents().writeBytes(copy.getBytes(StandardCharsets.UTF_8))) { say(number, "failed", "not written"); return; }
        client().commitAndClose(snapshot, change(label, day)).addOnCompleteListener(WORK, t -> say(number, t.isSuccessful() ? "kept" : "failed", why(t)));
    }

    private static SnapshotMetadataChange change(String label, long day) {
        return new SnapshotMetadataChange.Builder().setDescription(label).setProgressValue(day).build();
    }

    private static String text(Snapshot s) throws IOException {
        byte[] b = s.getSnapshotContents().readFully();
        return b == null ? "" : new String(b, StandardCharsets.UTF_8);
    }

    // ------------------------------------------------------------------ Block Store

    private static void phoneRead(int number, Task<RetrieveBytesResponse> t, String seen, String copy) throws IOException {
        if (!t.isSuccessful()) { say(number, "failed", why(t)); return; }
        RetrieveBytesResponse.BlockstoreData data = t.getResult().getBlockstoreDataMap().get(NAME);
        String there = data == null || data.getBytes().length == 0 ? "" : unzip(data.getBytes());
        if (there.equals(copy)) { say(number, "kept", ""); return; }
        if (there.equals(seen)) { phoneWrite(number, copy); return; }
        say(number, "found", there);
        say(number, "open", "");
    }

    private static void phoneWrite(int number, String copy) throws IOException {
        StoreBytesData data = new StoreBytesData.Builder().setKey(NAME).setBytes(zip(copy)).setShouldBackupToCloud(true).build();
        Blockstore.getClient(activity).storeBytes(data).addOnCompleteListener(WORK, t -> say(number, t.isSuccessful() ? "kept" : "failed", why(t)));
    }

    static byte[] zip(String text) throws IOException {
        ByteArrayOutputStream out = new ByteArrayOutputStream();
        try (GZIPOutputStream gz = new GZIPOutputStream(out)) { gz.write(text.getBytes(StandardCharsets.UTF_8)); }
        return out.toByteArray();
    }

    static String unzip(byte[] bytes) throws IOException {
        ByteArrayOutputStream out = new ByteArrayOutputStream();
        try (GZIPInputStream gz = new GZIPInputStream(new ByteArrayInputStream(bytes))) {
            byte[] part = new byte[4096];
            for (int n; (n = gz.read(part)) > 0; ) out.write(part, 0, n);
        }
        return new String(out.toByteArray(), StandardCharsets.UTF_8);
    }

    // ------------------------------------------------------------------ small things

    private interface Step { void run() throws Exception; }

    /** Whatever goes wrong here, the game plays on: it hears "failed" and tries again later. */
    private static void guarded(int number, Step step) {
        try { step.run(); } catch (Exception e) { say(number, "failed", e.toString()); }
    }

    private static void say(int number, String what, String text) { NEWS.add(number + "|" + what + "|" + (text == null ? "" : text)); }

    private static String why(Task<?> t) { return t.getException() == null ? "" : t.getException().toString(); }
}
