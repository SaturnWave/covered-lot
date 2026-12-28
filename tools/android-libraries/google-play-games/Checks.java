import android.app.Activity;
import android.os.MainThread;

import com.google.android.gms.games.PlayGames;
import com.saturnwave.deduce.games.GooglePlayGames;

import java.util.ArrayList;
import java.util.List;

/**
 * Plays GooglePlayGames.java on this machine, which holds no Android: against a make-believe of Google Play Games, with
 * Google's own classes for what it tells. tools/check-android-libraries.sh runs it.
 */
public final class Checks {
    /** How long, in milliseconds, Google may take for its answer while the game is in front. */
    private static final long PATIENCE = 30_000;

    /** What the library said since it was last asked. */
    private final List<String> said = new ArrayList<>();

    private Activity game;
    private GooglePlayGames playGames;
    private int faults;

    public static void main(String[] arguments) {
        Checks checks = new Checks();
        checks.aPlayerWhoSignsInComesWithACode();
        checks.googlesLibraryStartsWithTheFirstQuestionAndOnce();
        checks.aPlayerWhoDoesNotSignInHasNoCode();
        checks.whatGoogleCanNotDoIsNoCode();
        checks.googlesSilenceEndsWhileTheGameIsInFront();
        checks.aPlayerInGooglesWindowHasAllTheTimeTheyWant();
        checks.whatComesTooLateCountsNoMore();
        System.out.println(checks.faults == 0 ? "every check held" : checks.faults + " faults");
        System.exit(checks.faults == 0 ? 0 : 1);
    }

    private void aPlayerWhoSignsInComesWithACode() {
        start("a player who signs in comes with a code for the game's service, and with nothing else");
        playGames.signIn();
        asked();
        MainThread.letGoBy(0);
        asked("start", "sign in");
        last(PlayGames.SIGN_INS).setResult(PlayGames.signedIn(true));
        says();
        MainThread.letGoBy(0);
        asked("start", "sign in", "a code for the-service");
        last(PlayGames.CODES).setResult("4/a-code");
        MainThread.letGoBy(0);
        says("{'says':'code','code':'4\\/a-code'}");
        MainThread.letGoBy(PATIENCE);
        says();
    }

    private void googlesLibraryStartsWithTheFirstQuestionAndOnce() {
        start("Google's library starts with the first question, and once");
        MainThread.letGoBy(PATIENCE);
        asked();
        playGames.signIn();
        MainThread.letGoBy(0);
        last(PlayGames.SIGN_INS).setResult(PlayGames.signedIn(false));
        MainThread.letGoBy(0);
        playGames.signIn();
        MainThread.letGoBy(0);
        asked("start", "sign in", "sign in");
    }

    private void aPlayerWhoDoesNotSignInHasNoCode() {
        start("a player who closes Google's window has no code, and none is asked for");
        playGames.signIn();
        MainThread.letGoBy(0);
        last(PlayGames.SIGN_INS).setResult(PlayGames.signedIn(false));
        MainThread.letGoBy(0);
        says("{'says':'none'}");
        asked("start", "sign in");
    }

    private void whatGoogleCanNotDoIsNoCode() {
        start("a sign-in that Google can't do is no code");
        playGames.signIn();
        MainThread.letGoBy(0);
        last(PlayGames.SIGN_INS).setException(new IllegalStateException("no network"));
        MainThread.letGoBy(0);
        says("{'says':'none'}");

        for (String none : new String[] {null, "an error"}) {
            start("a code that Google can't give is none: " + none);
            playGames.signIn();
            MainThread.letGoBy(0);
            last(PlayGames.SIGN_INS).setResult(PlayGames.signedIn(true));
            MainThread.letGoBy(0);
            if (none == null) {
                last(PlayGames.CODES).setResult(null);
            } else {
                last(PlayGames.CODES).setException(new IllegalStateException(none));
            }

            MainThread.letGoBy(0);
            says("{'says':'none'}");
        }
    }

    private void googlesSilenceEndsWhileTheGameIsInFront() {
        start("Google's silence ends after a while, whichever of the two it does not answer");
        playGames.signIn();
        MainThread.letGoBy(PATIENCE - 1);
        says();
        MainThread.letGoBy(1);
        says("{'says':'none'}");

        playGames.signIn();
        MainThread.letGoBy(0);
        last(PlayGames.SIGN_INS).setResult(PlayGames.signedIn(true));
        MainThread.letGoBy(PATIENCE);
        says("{'says':'none'}");
    }

    private void aPlayerInGooglesWindowHasAllTheTimeTheyWant() {
        start("while Google's window covers the game the player takes their time");
        playGames.signIn();
        MainThread.letGoBy(PATIENCE - 1);
        game.getApplication().cover(new Activity());
        game.getApplication().cover(game);
        MainThread.letGoBy(20 * PATIENCE);
        says();
        game.getApplication().bringToTheFront(new Activity());
        MainThread.letGoBy(PATIENCE);
        says();
        game.getApplication().bringToTheFront(game);
        MainThread.letGoBy(PATIENCE - 1);
        says();
        MainThread.letGoBy(1);
        says("{'says':'none'}");
        game.getApplication().bringToTheFront(game);
        MainThread.letGoBy(PATIENCE);
        says();
    }

    private void whatComesTooLateCountsNoMore() {
        start("what Google says to a question that has ended counts no more, also once the game has asked again");
        playGames.signIn();
        MainThread.letGoBy(PATIENCE);
        says("{'says':'none'}");
        playGames.signIn();
        MainThread.letGoBy(0);
        PlayGames.SIGN_INS.get(0).setResult(PlayGames.signedIn(true));
        MainThread.letGoBy(0);
        says();
        check("no code is asked for", PlayGames.CODES.isEmpty());

        PlayGames.SIGN_INS.get(1).setResult(PlayGames.signedIn(true));
        MainThread.letGoBy(PATIENCE);
        says("{'says':'none'}");
        playGames.signIn();
        MainThread.letGoBy(0);
        last(PlayGames.CODES).setResult("an earlier one");
        MainThread.letGoBy(0);
        says();
    }

    private void start(String what) {
        System.out.println("- " + what);
        MainThread.clear();
        PlayGames.CALLS.clear();
        PlayGames.SIGN_INS.clear();
        PlayGames.CODES.clear();
        said.clear();
        game = new Activity();
        playGames = new GooglePlayGames(game, "the-service", answer -> {
            check("it speaks on the main thread", MainThread.isRunning());
            said.add(answer);
        });
    }

    private static <T> T last(List<T> all) {
        return all.get(all.size() - 1);
    }

    private void asked(String... expected) {
        check("Google was asked for " + PlayGames.CALLS + ", not " + List.of(expected), PlayGames.CALLS.equals(List.of(expected)));
    }

    /** The library said these lines, and no other, since it was last asked. */
    private void says(String... expected) {
        List<String> lines = List.of(expected).stream().map(line -> line.replace('\'', '"')).toList();
        check("it said " + said + ", not " + lines, said.equals(lines));
        said.clear();
    }

    private void check(String what, boolean holds) {
        if (!holds) {
            faults++;
            System.out.println("  FAULT  " + what);
        }
    }
}
