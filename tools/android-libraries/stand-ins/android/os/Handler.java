package android.os;

/** Stands in for Android's: what is posted runs on {@link MainThread}. */
public class Handler {
    public Handler(Looper looper) {
    }

    public final boolean post(Runnable work) {
        return postDelayed(work, 0);
    }

    public final boolean postDelayed(Runnable work, long milliseconds) {
        MainThread.add(work, milliseconds);
        return true;
    }

    public final void removeCallbacks(Runnable work) {
        MainThread.remove(work);
    }
}
