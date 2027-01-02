package maeda;

import com.google.android.gms.games.SnapshotsClient;
import com.google.android.gms.games.snapshot.*;
import com.google.android.gms.tasks.*;
import java.lang.reflect.Proxy;
import java.nio.charset.StandardCharsets;
import java.util.*;

/** Google's saved games, pretend: one drawer, and as many conflicts as a test asks for. */
public final class FakeGames {
    public String server = ""; public final ArrayDeque<String> conflicts = new ArrayDeque<>(); public int commits, resolves, discards, opens; public Exception fail; public boolean failCommit;
    public String lastDescription; public Long lastDay;

    final class Box { byte[] b; Box(String s) { b = s.getBytes(StandardCharsets.UTF_8); } }
    private SnapshotContents contents(Box x) {
        return (SnapshotContents) Proxy.newProxyInstance(getClass().getClassLoader(), new Class[]{SnapshotContents.class}, (p, m, a) -> switch (m.getName()) {
            case "readFully" -> x.b; case "writeBytes" -> { x.b = (byte[]) a[0]; yield true; } case "isClosed" -> false; case "toString" -> new String(x.b, StandardCharsets.UTF_8); default -> null; });
    }
    private Snapshot snap(Box x) {
        SnapshotContents c = contents(x);
        SnapshotMetadata meta = (SnapshotMetadata) Proxy.newProxyInstance(getClass().getClassLoader(), new Class[]{SnapshotMetadata.class}, (p, m, a) -> m.getName().equals("getSnapshotId") ? "id1" : m.getReturnType() == long.class ? (Object) 0L : null);
        return (Snapshot) Proxy.newProxyInstance(getClass().getClassLoader(), new Class[]{Snapshot.class}, (p, m, a) -> switch (m.getName()) { case "getSnapshotContents" -> c; case "getMetadata" -> meta; case "toString" -> c.toString(); default -> null; });
    }
    private Object answer() {
        if (fail != null) return Tasks.forException(fail);
        if (!conflicts.isEmpty()) return Tasks.forResult(new SnapshotsClient.DataOrConflict<Snapshot>(null, new SnapshotsClient.SnapshotConflict(snap(new Box(server)), "c" + conflicts.size(), snap(new Box(conflicts.poll())), contents(new Box("")))));
        return Tasks.forResult(new SnapshotsClient.DataOrConflict<>(snap(new Box(server)), null));
    }
    public SnapshotsClient client() {
        return (SnapshotsClient) Proxy.newProxyInstance(getClass().getClassLoader(), new Class[]{SnapshotsClient.class}, (p, m, a) -> switch (m.getName()) {
            case "open" -> { opens++; if (a.length != 3 || !"maeda_progress_v1".equals(a[0]) || (int) a[2] != SnapshotsClient.RESOLUTION_POLICY_MANUAL) throw new IllegalStateException("open"); yield answer(); }
            case "resolveConflict" -> { resolves++; if (!"id1".equals(a[1])) throw new IllegalStateException("resolve"); server = a[3].toString(); yield answer(); }
            case "commitAndClose" -> { if (failCommit) yield Tasks.forException(new Exception("commit")); commits++; server = ((Snapshot) a[0]).toString(); SnapshotMetadataChange c = (SnapshotMetadataChange) a[1]; lastDescription = c.getDescription(); lastDay = c.getProgressValue(); yield Tasks.forResult(null); }
            case "discardAndClose" -> { discards++; yield Tasks.forResult(null); }
            default -> throw new UnsupportedOperationException(m.getName()); });
    }
    public void plug() { MaedaBackup.snapshots = client(); }
    public static void unplug() { MaedaBackup.snapshots = null; }
    public static int zipped(String s) throws Exception { return MaedaBackup.zip(s).length; }
}
