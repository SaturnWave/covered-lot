package com.google.android.gms.games;

import android.app.Application;
import android.content.Context;

/** Stands in for Google's: it notes that its library is started, which takes the app and no window of its. */
public final class PlayGamesSdk {
    private PlayGamesSdk() {
    }

    public static void initialize(Context context) {
        PlayGames.CALLS.add(context instanceof Application ? "start" : "start with something else than the app");
    }
}
