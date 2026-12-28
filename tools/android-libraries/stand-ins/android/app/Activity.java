package android.app;

import android.content.Context;

/** Stands in for Android's. */
public class Activity extends Context {
    private final Application application = new Application();

    public final Application getApplication() {
        return application;
    }

    @Override
    public Context getApplicationContext() {
        return application;
    }
}
