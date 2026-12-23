package com.saturnwave.deduce;

import android.content.Context;
import android.media.AudioManager;

/**
 * Whether the game's music may play (P15 item 3): only while the game holds Android's audio focus, which it asks for
 * each time it comes to the front, and only if no other app plays then, so that the player's own music or podcast goes
 * on and the game's stays silent under it. An app that begins to play later takes the focus and gets the silence it asks
 * for: a call for a while, another player until the game comes to the front anew. The effects, short and quiet, sound
 * either way.
 */
final class MusicFocus implements AudioManager.OnAudioFocusChangeListener {
    private final AudioManager audio;

    /** Set on the UI thread; read on Unity's thread, which asks whether the music may play. */
    private volatile boolean held;

    MusicFocus(Context context) {
        audio = (AudioManager) context.getSystemService(Context.AUDIO_SERVICE);
    }

    boolean isHeld() {
        return held;
    }

    /**
     * To be called before Unity's own output goes on, which would count as a music that plays. The older form of the
     * request serves every Android the game runs on: the newer one is missing on Android 7.1.
     */
    @SuppressWarnings("deprecation")
    void takeUnlessAnotherAppPlays() {
        held = !audio.isMusicActive()
                && audio.requestAudioFocus(this, AudioManager.STREAM_MUSIC, AudioManager.AUDIOFOCUS_GAIN)
                == AudioManager.AUDIOFOCUS_REQUEST_GRANTED;
    }

    @SuppressWarnings("deprecation")
    void giveUp() {
        held = false;
        audio.abandonAudioFocus(this);
    }

    @Override
    public void onAudioFocusChange(int change) {
        switch (change) {
            case AudioManager.AUDIOFOCUS_GAIN:
                held = true;
                break;
            case AudioManager.AUDIOFOCUS_LOSS:
            case AudioManager.AUDIOFOCUS_LOSS_TRANSIENT:
                held = false;
                break;
            default:
                // A short word from another app, as a navigator's, over which the music may go on.
                break;
        }
    }
}
