package com.google.android.gms.games;

import android.app.Activity;
import android.os.MainThread;

import com.google.android.gms.games.gamessignin.AuthResponse;
import com.google.android.gms.games.gamessignin.AuthScope;
import com.google.android.gms.tasks.Task;
import com.google.android.gms.tasks.TaskCompletionSource;

import java.lang.reflect.Field;
import java.util.ArrayList;
import java.util.List;

/** Stands in for Google's: what it is asked waits until the checks answer in Google's place. */
public final class PlayGames {
    /** What it was asked, in order. */
    public static final List<String> CALLS = new ArrayList<>();

    /** The sign-ins asked for, the last one last. */
    public static final List<TaskCompletionSource<AuthenticationResult>> SIGN_INS = new ArrayList<>();

    /** The codes asked for, the last one last. */
    public static final List<TaskCompletionSource<String>> CODES = new ArrayList<>();

    private PlayGames() {
    }

    public static GamesSignInClient getGamesSignInClient(Activity activity) {
        if (!CALLS.contains("start")) {
            throw new IllegalStateException("Google's library is asked before it is started.");
        }

        return new Client();
    }

    /** Google's own word that the player is signed in, or is not: its class has one object for each. */
    public static AuthenticationResult signedIn(boolean isSignedIn) {
        try {
            for (Field field : AuthenticationResult.class.getDeclaredFields()) {
                if (field.getType() == AuthenticationResult.class && ((AuthenticationResult) field.get(null)).isAuthenticated() == isSignedIn) {
                    return (AuthenticationResult) field.get(null);
                }
            }
        } catch (IllegalAccessException e) {
            throw new IllegalStateException("Google's class keeps its words to itself now.", e);
        }

        throw new IllegalStateException("Google's class has no such word any more.");
    }

    private static <T> Task<T> waiting(String call, List<TaskCompletionSource<T>> questions) {
        CALLS.add(MainThread.isRunning() ? call : call + " beside the main thread");
        TaskCompletionSource<T> question = new TaskCompletionSource<>();
        questions.add(question);
        return question.getTask();
    }

    private static final class Client implements GamesSignInClient {
        @Override
        public Task<AuthenticationResult> isAuthenticated() {
            throw new UnsupportedOperationException("The game does not ask that.");
        }

        @Override
        public Task<AuthenticationResult> signIn() {
            return waiting("sign in", SIGN_INS);
        }

        @Override
        public Task<String> requestServerSideAccess(String server, boolean forLater) {
            return waiting("a code for " + server + (forLater ? ", good for later too" : ""), CODES);
        }

        @Override
        public Task<AuthResponse> requestServerSideAccess(String server, boolean forLater, List<AuthScope> scopes) {
            throw new UnsupportedOperationException("The game asks for nothing more about the player.");
        }
    }
}
