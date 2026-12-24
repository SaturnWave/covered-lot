package android.os;

import java.util.ArrayList;
import java.util.List;

/** Android's main thread as the checks play it: its work waits until they let time go by. */
public final class MainThread {
    private static final List<Work> WAITING = new ArrayList<>();
    private static long now;
    private static boolean isRunning;

    private MainThread() {
    }

    /** Whether what runs now runs on the main thread. */
    public static boolean isRunning() {
        return isRunning;
    }

    /** Forgets the work that waits. */
    public static void clear() {
        WAITING.clear();
    }

    /** Lets this much time go by, in which all work that falls due is done, the earliest first. */
    public static void letGoBy(long milliseconds) {
        long end = now + milliseconds;
        for (Work next = dueUntil(end); next != null; next = dueUntil(end)) {
            WAITING.remove(next);
            now = Math.max(now, next.at);
            isRunning = true;
            next.work.run();
            isRunning = false;
        }

        now = end;
    }

    /** Runs the work as another thread would. */
    public static void elsewhere(Runnable work) {
        boolean wasRunning = isRunning;
        isRunning = false;
        work.run();
        isRunning = wasRunning;
    }

    static void add(Runnable work, long milliseconds) {
        WAITING.add(new Work(work, now + milliseconds));
    }

    static void remove(Runnable work) {
        WAITING.removeIf(waiting -> waiting.work == work);
    }

    /** The work that falls due first, by the end at the latest; of two at one time the one added first. Null when there is none. */
    private static Work dueUntil(long end) {
        Work first = null;
        for (Work waiting : WAITING) {
            if (waiting.at <= end && (first == null || waiting.at < first.at)) {
                first = waiting;
            }
        }

        return first;
    }

    private static final class Work {
        private final Runnable work;
        private final long at;

        private Work(Runnable work, long at) {
            this.work = work;
            this.at = at;
        }
    }
}
