package com.google.android.ump;

import android.app.Activity;
import android.content.Context;

/** Stands in for the ways into Google's library for consent: the make-believe one is the checks' ({@link ConsentServers}). */
public final class UserMessagingPlatform {
    /** Google's own. */
    public interface OnConsentFormLoadSuccessListener {
        void onConsentFormLoadSuccess(ConsentForm form);
    }

    /** Google's own. */
    public interface OnConsentFormLoadFailureListener {
        void onConsentFormLoadFailure(FormError error);
    }

    private static ConsentServers servers;

    private UserMessagingPlatform() {
    }

    /** Asks these servers from now on. */
    public static void ask(ConsentServers answering) {
        servers = answering;
    }

    public static ConsentInformation getConsentInformation(Context context) {
        return servers;
    }

    public static void loadConsentForm(Context context, OnConsentFormLoadSuccessListener loaded, OnConsentFormLoadFailureListener failed) {
        servers.loadTheForm(loaded, failed);
    }

    public static void showPrivacyOptionsForm(Activity activity, ConsentForm.OnConsentFormDismissedListener closed) {
        servers.showTheOptions(closed);
    }
}
