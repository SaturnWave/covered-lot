package com.google.android.gms.ads.rewarded;

import android.app.Activity;
import android.content.Context;

import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.OnUserEarnedRewardListener;

import java.util.ArrayList;
import java.util.List;

/** Stands in for Google's: an ad with a reward, whose course the checks play. */
public final class RewardedAd {
    /** Whom to tell of each question, in the order they were asked. */
    public static final List<RewardedAdLoadCallback> QUESTIONS = new ArrayList<>();

    /** Whom to tell of the ad's course, and of its reward. */
    public FullScreenContentCallback course;
    public OnUserEarnedRewardListener reward;

    public static void load(Context context, String unit, AdRequest request, RewardedAdLoadCallback answered) {
        MobileAds.CALLS.add("load " + unit);
        QUESTIONS.add(answered);
    }

    public void setFullScreenContentCallback(FullScreenContentCallback course) {
        this.course = course;
    }

    public void setImmersiveMode(boolean isImmersive) {
        MobileAds.CALLS.add(isImmersive ? "without the phone's bars" : "with the phone's bars");
    }

    public void show(Activity activity, OnUserEarnedRewardListener reward) {
        MobileAds.CALLS.add("show an ad with a reward");
        this.reward = reward;
    }
}
