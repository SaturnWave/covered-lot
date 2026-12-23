package com.saturnwave.deduce;

import android.content.pm.ActivityInfo;
import android.content.res.Configuration;
import android.graphics.Rect;
import android.os.Build;
import android.os.Bundle;

import com.unity3d.player.UnityPlayerGameActivity;

/**
 * Unity's GameActivity with the game's one orientation rule (Q176): upright only on a display whose short side is under
 * 600 dp, which is every phone and a foldable's cover screen; free to turn on a larger display, as far as the user's
 * rotation lock allows. The manifest asks for fullUser (Player Settings' Auto Rotation), and this class narrows that
 * before the first frame and again whenever a fold, an unfold or a move to another display changes the display.
 * Unity's player asks for its own orientation at start, when the rotation lock changes and after every surface resize;
 * each of those requests is answered with this rule's choice instead. The activity also finds out whether the game's
 * music may play, each time the game comes to the front (MusicFocus). It is a Java source plug-in, compiled in Unity's
 * library beside the activity it extends, and Assets/Plugins/Android/AndroidManifest.xml names it as the launcher.
 */
public final class CoveredLotActivity extends UnityPlayerGameActivity {
    /** Android's line between phones and large screens: a smallest width of 600 dp (sw600dp). */
    private static final int LARGE_SCREEN_DP = 600;

    /** The density Android counts one dp at: 160 dots per inch. */
    private static final float DOTS_PER_INCH_AT_ONE_PIXEL_PER_DP = 160f;

    /** Chosen on the UI thread; read on Unity's thread too, which calls setRequestedOrientation. */
    private volatile int chosenOrientation = ActivityInfo.SCREEN_ORIENTATION_PORTRAIT;

    /** Made before Unity's player, which asks it from its own thread. */
    private MusicFocus musicFocus;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        // Before Unity's player exists, so the first frame already has the choice and the player reads it back.
        chooseOrientation(getResources().getConfiguration());
        musicFocus = new MusicFocus(this);
        super.onCreate(savedInstanceState);
    }

    @Override
    protected void onResume() {
        // Before the game's own sound goes on, which would count as another app's.
        musicFocus.takeUnlessAnotherAppPlays();
        super.onResume();
    }

    @Override
    protected void onPause() {
        super.onPause();
        musicFocus.giveUp();
    }

    /** Whether no other app plays, asked by the game's speaker (Client/PhoneSpeaker.cs) on Unity's thread. */
    public boolean mayPlayMusic() {
        return musicFocus.isHeld();
    }

    @Override
    public void onConfigurationChanged(Configuration newConfig) {
        // Unity's configChanges hold orientation, screenLayout, screenSize, smallestScreenSize and density, so a fold,
        // an unfold or a move to another display arrives here instead of restarting the activity.
        chooseOrientation(newConfig);
        super.onConfigurationChanged(newConfig);
    }

    /** Every request, Unity's included, gets the rule's choice; what the caller asked for is not used. */
    @Override
    public void setRequestedOrientation(int requestedOrientation) {
        super.setRequestedOrientation(chosenOrientation);
    }

    private void chooseOrientation(Configuration configuration) {
        chosenOrientation = displayShortSideDp(configuration) < LARGE_SCREEN_DP
                ? ActivityInfo.SCREEN_ORIENTATION_PORTRAIT
                : ActivityInfo.SCREEN_ORIENTATION_FULL_USER;
        super.setRequestedOrientation(chosenOrientation);
    }

    /**
     * The short side of the display the activity is on, in dp, from the largest window it can get there: the window
     * itself can be narrower, letterboxed just after an unfold or half of a split screen. Before API 30, which has no
     * such measure, the configuration's smallest width stands in.
     */
    private int displayShortSideDp(Configuration configuration) {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.R) {
            return configuration.smallestScreenWidthDp;
        }
        Rect display = getWindowManager().getMaximumWindowMetrics().getBounds();
        float pixelsPerDp = configuration.densityDpi / DOTS_PER_INCH_AT_ONE_PIXEL_PER_DP;
        return (int) (Math.min(display.width(), display.height()) / pixelsPerDp);
    }
}
