package android.app;

import android.content.Context;
import android.os.Bundle;

import java.util.ArrayList;
import java.util.List;

/** Stands in for Android's: it tells who listens that an activity is in front when the checks say so. */
public class Application extends Context {
    /** Android's own. */
    public interface ActivityLifecycleCallbacks {
        void onActivityCreated(Activity activity, Bundle state);

        void onActivityStarted(Activity activity);

        void onActivityResumed(Activity activity);

        void onActivityPaused(Activity activity);

        void onActivityStopped(Activity activity);

        void onActivitySaveInstanceState(Activity activity, Bundle state);

        void onActivityDestroyed(Activity activity);
    }

    private final List<ActivityLifecycleCallbacks> listeners = new ArrayList<>();

    public void registerActivityLifecycleCallbacks(ActivityLifecycleCallbacks listener) {
        listeners.add(listener);
    }

    /** Another window comes over the activity. */
    public void cover(Activity activity) {
        for (ActivityLifecycleCallbacks listener : listeners) {
            listener.onActivityPaused(activity);
        }
    }

    /** The activity is in front again. */
    public void bringToTheFront(Activity activity) {
        for (ActivityLifecycleCallbacks listener : listeners) {
            listener.onActivityResumed(activity);
        }
    }

    @Override
    public Context getApplicationContext() {
        return this;
    }
}
