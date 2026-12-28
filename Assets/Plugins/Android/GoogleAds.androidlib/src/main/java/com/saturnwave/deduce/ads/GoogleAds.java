package com.saturnwave.deduce.ads;

import android.app.Activity;
import android.app.Application;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;

import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.RequestConfiguration;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.google.android.ump.ConsentForm;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentInformation.ConsentStatus;
import com.google.android.ump.ConsentInformation.PrivacyOptionsRequirementStatus;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.FormError;
import com.google.android.ump.UserMessagingPlatform;

import org.json.JSONException;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * Speaks with Google for the game's ads (P15 item 5): with its library for consent, which asks the player what the law
 * wants, and with its ad library, for one ad of each kind at a time. It decides nothing. What becomes of what the game asks
 * it passes on as a line of JSON, which the game reads (Core's GoogleAdsAnswerJson lists them all). Google's ad library
 * starts with the first ad the game asks for, never before, content above PG is kept out of all it brings (K24), and the
 * number it would make to know a player by within the maker's apps is off.
 *
 * <p>All of it runs on Android's main thread, whichever thread asks or answers, so nothing here is shared between two. The
 * game's own thread only hands its questions over.
 */
public final class GoogleAds {
    /** Hears all that becomes of the ads, on Android's main thread. */
    public interface Listener {
        void said(String answer);
    }

    /** What an answer holds beside its first word. */
    private interface Contents {
        void writeInto(JSONObject answer) throws JSONException;
    }

    /** The kinds of ads, as the game names them. */
    private static final String BETWEEN_LEVELS = "between-levels";
    private static final String REWARDED = "rewarded";

    /** How long, in milliseconds, Google may take to say that an ad is over once the game is in front again. */
    private static final long PATIENCE = 1_000;

    private final Handler main = new Handler(Looper.getMainLooper());
    private final Activity activity;
    private final String betweenLevelsUnit;
    private final String rewardedUnit;
    private final boolean isForTests;
    private final Listener listener;
    private final ConsentInformation consent;

    /** What waits for Google's ad library to start. */
    private final List<Runnable> waiting = new ArrayList<>();

    /** How often each kind was asked for. Only the answer to the last question counts. */
    private final Map<String, Integer> questions = new HashMap<>();

    /** What shows the ad of each kind that is loaded. */
    private final Map<String, Runnable> loaded = new HashMap<>();

    private boolean hasStarted;
    private boolean isShowing;

    /** Whether the app is one for trying ads out that has no questions for its players. */
    private boolean asksNobody;

    /** The form that is due, ready to show; null while none is. */
    private ConsentForm form;

    /** What becomes of the ad on screen. */
    private final FullScreenContentCallback course = new FullScreenContentCallback() {
        @Override
        public void onAdShowedFullScreenContent() {
            main.post(() -> say("opened"));
        }

        @Override
        public void onAdDismissedFullScreenContent() {
            main.post(GoogleAds.this::isOver);
        }

        @Override
        public void onAdFailedToShowFullScreenContent(AdError error) {
            main.post(GoogleAds.this::isOver);
        }
    };

    /**
     * @param betweenLevelsUnit the ad unit, at Google, of the ads that come between two levels
     * @param rewardedUnit      the ad unit of those that the player chooses to watch
     * @param isForTests        whether these are Google's own units, for trying ads out
     */
    public GoogleAds(Activity activity, String betweenLevelsUnit, String rewardedUnit, boolean isForTests, Listener listener) {
        this.activity = activity;
        this.betweenLevelsUnit = betweenLevelsUnit;
        this.rewardedUnit = rewardedUnit;
        this.isForTests = isForTests;
        this.listener = listener;
        consent = UserMessagingPlatform.getConsentInformation(activity);
        activity.getApplication().registerActivityLifecycleCallbacks(new GameInFront());
    }

    /** Asks Google's servers what this player must be asked. A form that is due is made ready before the answer is passed on. */
    public void askForConsent() {
        main.post(() -> consent.requestConsentInfoUpdate(
                activity,
                new ConsentRequestParameters.Builder().build(),
                () -> main.post(this::makeTheFormReady),
                error -> main.post(() -> {
                    asksNobody = isForTests && error.getErrorCode() == FormError.ErrorCode.INVALID_OPERATION;
                    sayConsent(false);
                })));
    }

    /** Shows the form that is due, over the game. */
    public void showForm() {
        main.post(() -> {
            if (form == null) {
                sayConsent(true);
                return;
            }

            ConsentForm due = form;
            form = null;
            due.show(activity, error -> main.post(() -> sayConsent(true)));
        });
    }

    /** Shows the form with which the player changes their answer. */
    public void showOptions() {
        main.post(() -> UserMessagingPlatform.showPrivacyOptionsForm(activity, error -> main.post(() -> sayConsent(true))));
    }

    /**
     * Has Google load an ad of this kind, in place of the one that waits.
     *
     * @param isSilent whether the player has switched the game's sounds off, which ads keep to
     */
    public void load(String kind, boolean isSilent) {
        main.post(() -> whenStarted(() -> {
            MobileAds.setAppMuted(isSilent);
            int question = questions.merge(kind, 1, Integer::sum);
            AdRequest request = new AdRequest.Builder().build();
            if (kind.equals(REWARDED)) {
                RewardedAd.load(activity, rewardedUnit, request, new RewardedAnswer(question));
            } else {
                InterstitialAd.load(activity, betweenLevelsUnit, request, new BetweenLevelsAnswer(question));
            }
        }));
    }

    /** Shows the ad of this kind that is loaded. Its last word is that it is closed, also when it does not open. */
    public void show(String kind, boolean isSilent) {
        main.post(() -> {
            Runnable ad = loaded.remove(kind);
            if (ad == null) {
                say("closed");
                return;
            }

            isShowing = true;
            MobileAds.setAppMuted(isSilent);
            ad.run();
        });
    }

    private void makeTheFormReady() {
        if (consent.getConsentStatus() != ConsentStatus.REQUIRED || !consent.isConsentFormAvailable()) {
            sayConsent(true);
            return;
        }

        UserMessagingPlatform.loadConsentForm(
                activity,
                ready -> main.post(() -> {
                    form = ready;
                    sayConsent(true);
                }),
                error -> main.post(() -> sayConsent(false)));
    }

    /** Google's library starts with the first question, away from the main thread, which it would hold up. */
    private void whenStarted(Runnable then) {
        if (hasStarted) {
            then.run();
            return;
        }

        waiting.add(then);
        if (waiting.size() == 1) {
            MobileAds.setRequestConfiguration(new RequestConfiguration.Builder()
                    .setMaxAdContentRating(RequestConfiguration.MAX_AD_CONTENT_RATING_PG)
                    .build());
            new Thread(() -> MobileAds.initialize(activity, status -> main.post(this::started)), "GoogleAds").start();
        }
    }

    /**
     * Google's library has started. Before it is asked for an ad, its own number for the player is off, which is on unless a
     * game says so. The library writes the choice down; it hears it again at every start, in case it once could not.
     */
    private void started() {
        MobileAds.putPublisherFirstPartyIdEnabled(false);
        hasStarted = true;
        List<Runnable> all = new ArrayList<>(waiting);
        waiting.clear();
        for (Runnable one : all) {
            one.run();
        }
    }

    /** An ad has come, unless the game has asked for another since. */
    private void keep(String kind, int question, Runnable show) {
        main.post(() -> {
            if (questions.get(kind) == question) {
                loaded.put(kind, show);
                say("loaded", answer -> answer.put("ad", kind));
            }
        });
    }

    private void none(String kind, int question) {
        main.post(() -> {
            if (questions.get(kind) == question) {
                loaded.remove(kind);
                say("none", answer -> answer.put("ad", kind));
            }
        });
    }

    /** The game shows again. It hears so once for each ad. */
    private void isOver() {
        if (isShowing) {
            isShowing = false;
            say("closed");
        }
    }

    /**
     * Tells what there is of the player's consent. An app whose questions nobody has written at AdMob gets an error for an
     * answer, and Google's library then lets it load no ad. For the game's own that must stay so; Google's for trying ads out
     * may be such a one, and its ads, which nobody pays for, load all the same.
     */
    private void sayConsent(boolean isAnswered) {
        boolean hasOptions = consent.getPrivacyOptionsRequirementStatus() == PrivacyOptionsRequirementStatus.REQUIRED;
        say("consent", answer -> answer
                .put("answered", isAnswered)
                .put("form", form != null)
                .put("options", hasOptions)
                .put("may-load", consent.canRequestAds() || asksNobody));
    }

    private void say(String word) {
        say(word, answer -> { });
    }

    private void say(String word, Contents contents) {
        JSONObject answer = new JSONObject();
        try {
            answer.put("says", word);
            contents.writeInto(answer);
        } catch (JSONException e) {
            throw new IllegalStateException("JSON takes every text and every flag.", e);
        }

        listener.said(answer.toString());
    }

    /** What Google answers to a question for an ad between two levels. */
    private final class BetweenLevelsAnswer extends InterstitialAdLoadCallback {
        private final int question;

        private BetweenLevelsAnswer(int question) {
            this.question = question;
        }

        @Override
        public void onAdLoaded(InterstitialAd ad) {
            keep(BETWEEN_LEVELS, question, () -> {
                ad.setFullScreenContentCallback(course);
                ad.setImmersiveMode(true);
                ad.show(activity);
            });
        }

        @Override
        public void onAdFailedToLoad(LoadAdError error) {
            none(BETWEEN_LEVELS, question);
        }
    }

    /** What Google answers to a question for an ad with a reward. */
    private final class RewardedAnswer extends RewardedAdLoadCallback {
        private final int question;

        private RewardedAnswer(int question) {
            this.question = question;
        }

        @Override
        public void onAdLoaded(RewardedAd ad) {
            keep(REWARDED, question, () -> {
                ad.setFullScreenContentCallback(course);
                ad.setImmersiveMode(true);
                ad.show(activity, reward -> main.post(() -> say("earned")));
            });
        }

        @Override
        public void onAdFailedToLoad(LoadAdError error) {
            none(REWARDED, question);
        }
    }

    /**
     * Tells when the game is in front again. Then no ad covers it any more, so one that Google has not said is over by then is
     * over all the same: Android ends an ad without a word when the player leaves it and comes back by the game's own icon.
     * The game waits for that word, and would wait for ever.
     */
    private final class GameInFront implements Application.ActivityLifecycleCallbacks {
        @Override
        public void onActivityResumed(Activity resumed) {
            if (resumed == activity && isShowing) {
                main.postDelayed(GoogleAds.this::isOver, PATIENCE);
            }
        }

        @Override
        public void onActivityCreated(Activity created, Bundle state) {
        }

        @Override
        public void onActivityStarted(Activity started) {
        }

        @Override
        public void onActivityPaused(Activity paused) {
        }

        @Override
        public void onActivityStopped(Activity stopped) {
        }

        @Override
        public void onActivitySaveInstanceState(Activity saved, Bundle state) {
        }

        @Override
        public void onActivityDestroyed(Activity destroyed) {
        }
    }
}
