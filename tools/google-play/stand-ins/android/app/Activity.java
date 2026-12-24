package android.app;

import android.content.Context;

/** Stands in for Android's. */
public class Activity extends Context {
    @Override
    public Context getApplicationContext() {
        return this;
    }
}
