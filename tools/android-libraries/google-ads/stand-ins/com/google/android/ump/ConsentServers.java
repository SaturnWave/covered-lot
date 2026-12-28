package com.google.android.ump;

import android.app.Activity;
import android.os.MainThread;

import java.util.ArrayList;
import java.util.List;

/**
 * A make-believe of Google's servers for consent, and of the player who answers their form: in a land where the law wants the
 * form, or elsewhere. Like Google's library it answers on a thread that is not the main one.
 */
public final class ConsentServers implements ConsentInformation {
    /** What was asked of them, in order. */
    public final List<String> calls = new ArrayList<>();

    /** Whether they can be reached, and whether they give the form out. */
    public boolean areReached = true;
    public boolean giveTheForm = true;

    private final boolean lawWantsTheForm;
    private boolean hasQuestions = true;
    private boolean hasAsked;
    private boolean isAnswered;
    private ConsentForm.OnConsentFormDismissedListener closed;

    public ConsentServers(boolean lawWantsTheForm, boolean isAnsweredBefore) {
        this.lawWantsTheForm = lawWantsTheForm;
        isAnswered = isAnsweredBefore;
    }

    /** Servers that know the app, but no questions for its players: nobody has written them at AdMob. */
    public static ConsentServers withoutQuestions() {
        ConsentServers servers = new ConsentServers(false, false);
        servers.hasQuestions = false;
        return servers;
    }

    @Override
    public int getConsentStatus() {
        return !hasAsked || !hasQuestions ? ConsentStatus.UNKNOWN : !lawWantsTheForm ? ConsentStatus.NOT_REQUIRED : isAnswered ? ConsentStatus.OBTAINED : ConsentStatus.REQUIRED;
    }

    @Override
    public PrivacyOptionsRequirementStatus getPrivacyOptionsRequirementStatus() {
        return lawWantsTheForm && isAnswered ? PrivacyOptionsRequirementStatus.REQUIRED : PrivacyOptionsRequirementStatus.NOT_REQUIRED;
    }

    @Override
    public void requestConsentInfoUpdate(
            Activity activity, ConsentRequestParameters asked, OnConsentInfoUpdateSuccessListener answered, OnConsentInfoUpdateFailureListener failed) {
        calls.add("ask");
        hasAsked = true;
        if (areReached && hasQuestions) {
            MainThread.elsewhere(answered::onConsentInfoUpdateSuccess);
        } else {
            int why = areReached ? FormError.ErrorCode.INVALID_OPERATION : FormError.ErrorCode.INTERNET_ERROR;
            MainThread.elsewhere(() -> failed.onConsentInfoUpdateFailure(new FormError(why, "why")));
        }
    }

    /** As Google's: by an answer of an earlier start too, once they have been asked in this one. */
    @Override
    public boolean canRequestAds() {
        return hasAsked && hasQuestions && (isAnswered || (areReached && !lawWantsTheForm));
    }

    @Override
    public boolean isConsentFormAvailable() {
        return lawWantsTheForm;
    }

    @Override
    public void reset() {
        throw new UnsupportedOperationException("A game forgets no answer.");
    }

    /** The player answers the form on screen. */
    public void playerAnswers() {
        isAnswered = true;
        ConsentForm.OnConsentFormDismissedListener told = closed;
        closed = null;
        MainThread.elsewhere(() -> told.onConsentFormDismissed(null));
    }

    void loadTheForm(UserMessagingPlatform.OnConsentFormLoadSuccessListener loaded, UserMessagingPlatform.OnConsentFormLoadFailureListener failed) {
        calls.add("load the form");
        if (giveTheForm) {
            MainThread.elsewhere(() -> loaded.onConsentFormLoadSuccess((activity, told) -> {
                calls.add("show the form");
                closed = told;
            }));
        } else {
            MainThread.elsewhere(() -> failed.onConsentFormLoadFailure(null));
        }
    }

    void showTheOptions(ConsentForm.OnConsentFormDismissedListener told) {
        calls.add("show the options");
        closed = told;
    }
}
