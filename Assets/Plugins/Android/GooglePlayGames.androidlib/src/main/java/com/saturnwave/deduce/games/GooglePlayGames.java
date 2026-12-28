package com.saturnwave.deduce.games;

import android.app.Activity;
import android.app.Application;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;

import com.google.android.gms.games.GamesSignInClient;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.PlayGamesSdk;

import org.json.JSONException;
import org.json.JSONObject;

import java.util.Optional;

/**
 * Asks Google Play Games who plays on this phone (P15 item 7, Q114), through Google's library for it, which shows the player
 * its own window when they are not signed in there yet. What the game gets of it is a code, by which its sign-in service
 * learns from Google which player that is; nothing is asked for beyond that. Google's library starts with the first question
 * and never before, as its start signs the player in and greets them.
 *
 * <p>Each question gets one answer, as a line of JSON, which the game reads (Core's PlayGamesAnswerJson). The code in it is a
 * key to the player's account until it is used, so it goes to the game alone, and into no log.
 *
 * <p>All of it runs on Android's main thread, on which Google's library answers too, so nothing here is shared between two.
 * The game's own thread only hands its questions over.
 */
public final class GooglePlayGames {
    /** Hears each answer, on Android's main thread. */
    public interface Listener {
        void said(String answer);
    }

    /** How long, in milliseconds, Google may take for its answer while the game is in front. */
    private static final long PATIENCE = 30_000;

    private final Handler main = new Handler(Looper.getMainLooper());
    private final Activity activity;
    private final String server;
    private final Listener listener;

    private boolean hasStarted;

    /** The question asked last; null before the first. */
    private Question question;

    /** @param server the id by which Google knows the game's sign-in service, for which the codes are */
    public GooglePlayGames(Activity activity, String server, Listener listener) {
        this.activity = activity;
        this.server = server;
        this.listener = listener;
        activity.getApplication().registerActivityLifecycleCallbacks(new GameInFront());
    }

    /** Signs the player in to Google Play Games, if they are not, and answers with a new code of theirs, or with none. */
    public void signIn() {
        main.post(() -> {
            if (!hasStarted) {
                hasStarted = true;
                PlayGamesSdk.initialize(activity.getApplicationContext());
            }

            question = new Question();
            question.ask();
        });
    }

    private void say(Optional<String> code) {
        String answer;
        try {
            answer = answerWith(code).toString();
        } catch (JSONException e) {
            throw new IllegalStateException("JSON takes every text.", e);
        }

        listener.said(answer);
    }

    private static JSONObject answerWith(Optional<String> code) throws JSONException {
        JSONObject answer = new JSONObject().put("says", code.isPresent() ? "code" : "none");
        return code.isPresent() ? answer.put("code", code.get()) : answer;
    }

    /**
     * A question of the game's to Google. It ends with the first answer that comes, and with none once Google has taken too
     * long: the game waits for that word, and would wait for ever. What Google says after it counts no more.
     */
    private final class Question {
        private final Runnable patienceIsOver = () -> end(Optional.empty());
        private boolean hasEnded;

        private void ask() {
            goOnWaiting();
            GamesSignInClient google = PlayGames.getGamesSignInClient(activity);
            google.signIn().addOnCompleteListener(signedIn -> {
                if (hasEnded) {
                    return;
                }

                if (signedIn.isSuccessful() && signedIn.getResult().isAuthenticated()) {
                    google.requestServerSideAccess(server, false).addOnCompleteListener(
                            given -> end(given.isSuccessful() ? Optional.ofNullable(given.getResult()) : Optional.empty()));
                } else {
                    end(Optional.empty());
                }
            });
        }

        /** Google's window covers the game, so it is the player who takes their time. */
        private void rest() {
            main.removeCallbacks(patienceIsOver);
        }

        /** The game is in front, so it is Google that is waited for, from now on. */
        private void goOnWaiting() {
            rest();
            if (!hasEnded) {
                main.postDelayed(patienceIsOver, PATIENCE);
            }
        }

        private void end(Optional<String> code) {
            if (!hasEnded) {
                hasEnded = true;
                rest();
                say(code);
            }
        }
    }

    /** Tells the question asked last whether the game is in front. */
    private final class GameInFront implements Application.ActivityLifecycleCallbacks {
        @Override
        public void onActivityPaused(Activity paused) {
            if (paused == activity && question != null) {
                question.rest();
            }
        }

        @Override
        public void onActivityResumed(Activity resumed) {
            if (resumed == activity && question != null) {
                question.goOnWaiting();
            }
        }

        @Override
        public void onActivityCreated(Activity created, Bundle state) {
        }

        @Override
        public void onActivityStarted(Activity started) {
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
