package com.google.android.gms.ads;

import android.content.Context;
import android.os.MainThread;

import com.google.android.gms.ads.initialization.OnInitializationCompleteListener;

import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

/**
 * Stands in for the ways into Google's ad library: a make-believe one, which starts and answers when the checks say so. Its
 * ads ({@link com.google.android.gms.ads.interstitial.InterstitialAd}, {@link com.google.android.gms.ads.rewarded.RewardedAd})
 * note here what the library under test asks of them.
 */
public final class MobileAds {
    /** What was asked of Google, in order. */
    public static final List<String> CALLS = new ArrayList<>();

    private static CountDownLatch asked;
    private static OnInitializationCompleteListener started;

    private MobileAds() {
    }

    /** Forgets all that was asked of the library before, and that it has started. */
    public static void clear() {
        CALLS.clear();
        asked = new CountDownLatch(1);
        started = null;
    }

    public static void setRequestConfiguration(RequestConfiguration configuration) {
        CALLS.add("content up to " + configuration.getMaxAdContentRating());
    }

    /** The library under test asks for it on a thread of its own, so nothing is written down here, but that it was asked. */
    public static void initialize(Context context, OnInitializationCompleteListener listener) {
        if (MainThread.isRunning()) {
            throw new IllegalStateException("The start would hold the main thread up.");
        }

        started = listener;
        asked.countDown();
    }

    public static void setAppMuted(boolean isMuted) {
        CALLS.add(isMuted ? "without sound" : "with sound");
    }

    /** Whether the library was asked to start. */
    public static boolean isAskedToStart() {
        return asked.getCount() == 0;
    }

    /** The library has started: it says so on a thread of its own. */
    public static void start() throws InterruptedException {
        if (!asked.await(10, TimeUnit.SECONDS)) {
            throw new IllegalStateException("Nobody asked the library to start.");
        }

        CALLS.add("started");
        MainThread.elsewhere(() -> started.onInitializationComplete(null));
    }
}
