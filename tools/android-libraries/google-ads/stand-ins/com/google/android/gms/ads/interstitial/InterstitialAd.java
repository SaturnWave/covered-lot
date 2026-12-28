package com.google.android.gms.ads.interstitial;

import android.app.Activity;
import android.content.Context;

import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.MobileAds;

import java.util.ArrayList;
import java.util.List;

/** Stands in for Google's: an ad whose course the checks play. */
public final class InterstitialAd {
    /** Whom to tell of each question, in the order they were asked. */
    public static final List<InterstitialAdLoadCallback> QUESTIONS = new ArrayList<>();

    /** Whom to tell of the ad's course. */
    public FullScreenContentCallback course;

    public static void load(Context context, String unit, AdRequest request, InterstitialAdLoadCallback answered) {
        MobileAds.CALLS.add("load " + unit);
        QUESTIONS.add(answered);
    }

    public void setFullScreenContentCallback(FullScreenContentCallback course) {
        this.course = course;
    }

    public void setImmersiveMode(boolean isImmersive) {
        MobileAds.CALLS.add(isImmersive ? "without the phone's bars" : "with the phone's bars");
    }

    public void show(Activity activity) {
        MobileAds.CALLS.add("show an ad between levels");
    }
}
