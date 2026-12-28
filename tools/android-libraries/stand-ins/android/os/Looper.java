package android.os;

/** Stands in for Android's, which has one main thread: {@link MainThread}. */
public final class Looper {
    private static final Looper MAIN = new Looper();

    private Looper() {
    }

    public static Looper getMainLooper() {
        return MAIN;
    }
}
