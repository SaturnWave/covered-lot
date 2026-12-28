import android.app.Activity;
import android.os.MainThread;

import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.ump.ConsentServers;
import com.google.android.ump.UserMessagingPlatform;
import com.saturnwave.deduce.ads.GoogleAds;

import java.util.ArrayList;
import java.util.List;

/**
 * Plays GoogleAds.java on this machine, which holds no Android: against a make-believe of Google's ad library and of its
 * servers for consent, with Google's own classes for what the two tell. tools/check-android-libraries.sh runs it.
 */
public final class Checks {
    /** How long, in milliseconds, Google may take to say that an ad is over once the game is in front again. */
    private static final long PATIENCE = 1_000;

    /** What the library said since it was last asked. */
    private final List<String> said = new ArrayList<>();

    private Activity game;
    private GoogleAds ads;
    private ConsentServers consent;
    private int faults;

    public static void main(String[] arguments) throws InterruptedException {
        Checks checks = new Checks();
        checks.aFormThatIsDueIsMadeReadyAndShownWhenTheGameSays();
        checks.whereTheLawWantsNoneNobodyIsAsked();
        checks.withoutAnAnswerTheOneOfAnEarlierStartCounts();
        checks.anAppWithoutQuestionsShowsAdsForTestsAlone();
        checks.googlesLibraryStartsWithTheFirstQuestionForAnAd();
        checks.anAdBetweenLevelsTellsOfItsCourse();
        checks.aRewardIsToldAsItIsEarned();
        checks.withoutAnAdNothingOpens();
        checks.onlyTheAnswerToTheLastQuestionCounts();
        checks.anAdThatEndsWithoutAWordIsOverOnceTheGameIsInFront();
        checks.adsAreAsSilentAsTheGame();
        System.out.println(checks.faults == 0 ? "every check held" : checks.faults + " faults");
        System.exit(checks.faults == 0 ? 0 : 1);
    }

    private void aFormThatIsDueIsMadeReadyAndShownWhenTheGameSays() {
        start("a form that is due is made ready, shows when the game says so, and its answer is told", new ConsentServers(true, false));
        ads.askForConsent();
        MainThread.letGoBy(0);
        check("the servers were asked for " + consent.calls, consent.calls.equals(List.of("ask", "load the form")));
        says("{'says':'consent','answered':true,'form':true,'options':false,'may-load':false}");

        ads.showForm();
        MainThread.letGoBy(0);
        says();
        consent.playerAnswers();
        MainThread.letGoBy(0);
        says("{'says':'consent','answered':true,'form':false,'options':true,'may-load':true}");

        ads.showOptions();
        MainThread.letGoBy(0);
        consent.playerAnswers();
        MainThread.letGoBy(0);
        check("the servers were asked for " + consent.calls, consent.calls.equals(List.of("ask", "load the form", "show the form", "show the options")));
        says("{'says':'consent','answered':true,'form':false,'options':true,'may-load':true}");

        ads.showForm();
        MainThread.letGoBy(0);
        check("a form shows once", consent.calls.size() == 4);
        says("{'says':'consent','answered':true,'form':false,'options':true,'may-load':true}");
    }

    private void whereTheLawWantsNoneNobodyIsAsked() {
        start("where the law wants no form nobody is asked", new ConsentServers(false, false));
        ads.askForConsent();
        MainThread.letGoBy(0);
        check("the servers were asked for " + consent.calls, consent.calls.equals(List.of("ask")));
        says("{'says':'consent','answered':true,'form':false,'options':false,'may-load':true}");
    }

    private void withoutAnAnswerTheOneOfAnEarlierStartCounts() {
        start("while the servers can't be reached the player's answer of an earlier start counts", new ConsentServers(true, true));
        consent.areReached = false;
        ads.askForConsent();
        MainThread.letGoBy(0);
        says("{'says':'consent','answered':false,'form':false,'options':true,'may-load':true}");

        start("a form that can't be had is no answer", new ConsentServers(true, false));
        consent.giveTheForm = false;
        ads.askForConsent();
        MainThread.letGoBy(0);
        says("{'says':'consent','answered':false,'form':false,'options':false,'may-load':false}");
    }

    private void anAppWithoutQuestionsShowsAdsForTestsAlone() {
        for (boolean isForTests : new boolean[] {true, false}) {
            start("an app that nobody has written questions for shows ads only when they are for tests: " + isForTests, ConsentServers.withoutQuestions(), isForTests);
            ads.askForConsent();
            MainThread.letGoBy(0);
            says("{'says':'consent','answered':false,'form':false,'options':false,'may-load':" + isForTests + "}");
        }

        start("ads for tests wait for the servers as others do", new ConsentServers(true, false), true);
        consent.areReached = false;
        ads.askForConsent();
        MainThread.letGoBy(0);
        says("{'says':'consent','answered':false,'form':false,'options':false,'may-load':false}");
    }

    private void googlesLibraryStartsWithTheFirstQuestionForAnAd() throws InterruptedException {
        start("Google's ad library starts with the first question for an ad, and the questions wait for it", new ConsentServers(false, false));
        ads.askForConsent();
        MainThread.letGoBy(0);
        check("the question about consent starts nothing", !MobileAds.isAskedToStart());
        ads.load("rewarded", false);
        ads.load("between-levels", false);
        MainThread.letGoBy(0);
        asked("content up to PG");
        MobileAds.start();
        MainThread.letGoBy(0);
        asked("content up to PG", "started", "without Google's own number", "with sound", "load the chosen ones", "with sound", "load those between");
        ads.load("rewarded", false);
        MainThread.letGoBy(0);
        check("it starts once", MobileAds.CALLS.stream().filter("started"::equals).count() == 1);
    }

    private void anAdBetweenLevelsTellsOfItsCourse() throws InterruptedException {
        start("an ad between levels tells when it covers the game and when it is over", new ConsentServers(false, false));
        InterstitialAd ad = loadedBetweenLevels();
        says("{'says':'loaded','ad':'between-levels'}");
        ads.show("between-levels", false);
        MainThread.letGoBy(0);
        asked("with sound", "without the phone's bars", "show an ad between levels");
        says();
        MainThread.elsewhere(ad.course::onAdShowedFullScreenContent);
        MainThread.letGoBy(0);
        says("{'says':'opened'}");
        MainThread.elsewhere(ad.course::onAdDismissedFullScreenContent);
        MainThread.letGoBy(0);
        says("{'says':'closed'}");

        ad = loadedBetweenLevels();
        said.clear();
        ads.show("between-levels", false);
        MainThread.letGoBy(0);
        ad.course.onAdFailedToShowFullScreenContent(null);
        MainThread.letGoBy(0);
        says("{'says':'closed'}");
    }

    private void aRewardIsToldAsItIsEarned() throws InterruptedException {
        start("a reward is told as it is earned, before the ad is closed", new ConsentServers(false, false));
        RewardedAd ad = loadedWithAReward();
        says("{'says':'loaded','ad':'rewarded'}");
        ads.show("rewarded", false);
        MainThread.letGoBy(0);
        asked("with sound", "without the phone's bars", "show an ad with a reward");
        MainThread.elsewhere(ad.course::onAdShowedFullScreenContent);
        MainThread.elsewhere(() -> ad.reward.onUserEarnedReward(null));
        MainThread.elsewhere(ad.course::onAdDismissedFullScreenContent);
        MainThread.letGoBy(0);
        says("{'says':'opened'}", "{'says':'earned'}", "{'says':'closed'}");
    }

    private void withoutAnAdNothingOpens() throws InterruptedException {
        start("where there is no ad the game hears so, and one that it wants shown all the same is over", new ConsentServers(false, false));
        loadedWithAReward();
        said.clear();
        ads.load("rewarded", false);
        MainThread.letGoBy(0);
        MainThread.elsewhere(() -> last(RewardedAd.QUESTIONS).onAdFailedToLoad(null));
        MainThread.letGoBy(0);
        says("{'says':'none','ad':'rewarded'}");
        MobileAds.CALLS.clear();
        ads.show("rewarded", false);
        ads.show("between-levels", false);
        MainThread.letGoBy(0);
        asked();
        says("{'says':'closed'}", "{'says':'closed'}");
    }

    private void onlyTheAnswerToTheLastQuestionCounts() throws InterruptedException {
        start("only the answer to the last question counts", new ConsentServers(false, false));
        startTheLibrary();
        ads.load("between-levels", false);
        ads.load("between-levels", false);
        MainThread.letGoBy(0);
        InterstitialAd late = new InterstitialAd();
        InterstitialAd.QUESTIONS.get(0).onAdLoaded(late);
        InterstitialAd.QUESTIONS.get(0).onAdFailedToLoad(null);
        MainThread.letGoBy(0);
        says();
        InterstitialAd.QUESTIONS.get(1).onAdLoaded(new InterstitialAd());
        MainThread.letGoBy(0);
        says("{'says':'loaded','ad':'between-levels'}");
        ads.show("between-levels", false);
        MainThread.letGoBy(0);
        check("the late ad does not show", late.course == null);
    }

    private void anAdThatEndsWithoutAWordIsOverOnceTheGameIsInFront() throws InterruptedException {
        start("an ad that ends without a word is over a moment after the game is in front again", new ConsentServers(false, false));
        RewardedAd ad = loadedWithAReward();
        said.clear();
        ads.show("rewarded", false);
        MainThread.letGoBy(0);
        game.getApplication().bringToTheFront(new Activity());
        MainThread.letGoBy(10 * PATIENCE);
        says();
        game.getApplication().bringToTheFront(game);
        MainThread.letGoBy(PATIENCE - 1);
        says();
        MainThread.letGoBy(1);
        says("{'says':'closed'}");
        ad.course.onAdDismissedFullScreenContent();
        MainThread.letGoBy(0);
        says();

        start("Google's own word comes first, and is the only one", new ConsentServers(false, false));
        ad = loadedWithAReward();
        said.clear();
        ads.show("rewarded", false);
        MainThread.letGoBy(0);
        game.getApplication().bringToTheFront(game);
        ad.course.onAdDismissedFullScreenContent();
        MainThread.letGoBy(10 * PATIENCE);
        says("{'says':'closed'}");
        game.getApplication().bringToTheFront(game);
        MainThread.letGoBy(10 * PATIENCE);
        says();
    }

    private void adsAreAsSilentAsTheGame() throws InterruptedException {
        start("ads are as silent as the game", new ConsentServers(false, false));
        startTheLibrary();
        MobileAds.CALLS.clear();
        ads.load("rewarded", true);
        MainThread.letGoBy(0);
        last(RewardedAd.QUESTIONS).onAdLoaded(new RewardedAd());
        MainThread.letGoBy(0);
        ads.show("rewarded", false);
        MainThread.letGoBy(0);
        asked("without sound", "load the chosen ones", "with sound", "without the phone's bars", "show an ad with a reward");
    }

    /** Begins a check with a library of its own over these servers for consent. */
    private void start(String what, ConsentServers servers) {
        start(what, servers, false);
    }

    private void start(String what, ConsentServers servers, boolean isForTests) {
        System.out.println("- " + what);
        MainThread.clear();
        MobileAds.clear();
        InterstitialAd.QUESTIONS.clear();
        RewardedAd.QUESTIONS.clear();
        said.clear();
        consent = servers;
        UserMessagingPlatform.ask(servers);
        game = new Activity();
        ads = new GoogleAds(game, "those between", "the chosen ones", isForTests, answer -> {
            check("it speaks on the main thread", MainThread.isRunning());
            said.add(answer);
        });
    }

    /** Has Google's library started, by a question that nobody answers. */
    private void startTheLibrary() throws InterruptedException {
        if (!MobileAds.isAskedToStart()) {
            ads.load("rewarded", false);
            MainThread.letGoBy(0);
            MobileAds.start();
            MainThread.letGoBy(0);
        }
    }

    /** An ad between levels that is loaded and waits. */
    private InterstitialAd loadedBetweenLevels() throws InterruptedException {
        startTheLibrary();
        ads.load("between-levels", false);
        MainThread.letGoBy(0);
        InterstitialAd ad = new InterstitialAd();
        MainThread.elsewhere(() -> last(InterstitialAd.QUESTIONS).onAdLoaded(ad));
        MainThread.letGoBy(0);
        MobileAds.CALLS.clear();
        return ad;
    }

    /** An ad with a reward that is loaded and waits. */
    private RewardedAd loadedWithAReward() throws InterruptedException {
        startTheLibrary();
        ads.load("rewarded", false);
        MainThread.letGoBy(0);
        RewardedAd ad = new RewardedAd();
        MainThread.elsewhere(() -> last(RewardedAd.QUESTIONS).onAdLoaded(ad));
        MainThread.letGoBy(0);
        MobileAds.CALLS.clear();
        return ad;
    }

    private static <T> T last(List<T> all) {
        return all.get(all.size() - 1);
    }

    private void asked(String... expected) {
        check("Google was asked for " + MobileAds.CALLS + ", not " + List.of(expected), MobileAds.CALLS.equals(List.of(expected)));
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
