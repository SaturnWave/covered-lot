package com.saturnwave.deduce;

import android.app.Activity;
import android.content.ClipData;
import android.content.Intent;
import android.net.Uri;

import androidx.core.content.FileProvider;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;

/**
 * Hands a picture to Android's sheet for sharing, and lends the app the player picks there the file it lies in. No other
 * app may read the game's files, so a picture goes out as an address of this provider, which the message gives leave to
 * read. The provider is a class of the game's own, not androidx's: two of androidx's in one app, the other from an ads
 * library, would not merge. The library SharedPicture.androidlib declares it and names the one folder it lends from. This
 * is a Java source plug-in, compiled in Unity's library, which holds androidx.core for its GameActivity.
 */
public final class SharedPicture extends FileProvider {
    /** After the app's id, the name the manifest gives this provider. */
    private static final String AUTHORITY_SUFFIX = ".sharedpicture";

    /** The folder in the app's cache that the provider lends from (res/xml/covered_lot_shared_picture.xml). */
    private static final String FOLDER = "shared";

    /** The one file there, written over each time: Android may clear the cache, but pictures should not pile up until then. */
    private static final String FILE = "covered-lot.png";

    /**
     * Opens the sheet for a picture.
     *
     * @param title the sheet's title, on the phones that show one
     * @param png   the picture, packed as a PNG
     */
    public static void send(Activity activity, String title, byte[] png) throws IOException {
        Uri address = getUriForFile(activity, activity.getPackageName() + AUTHORITY_SUFFIX, written(activity, png));
        Intent message = new Intent(Intent.ACTION_SEND)
                .setType("image/png")
                .putExtra(Intent.EXTRA_STREAM, address)
                .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);

        // The clip passes the leave to read on through the chooser, whose sheet shows the picture itself.
        message.setClipData(ClipData.newRawUri(null, address));
        activity.startActivity(Intent.createChooser(message, title));
    }

    private static File written(Activity activity, byte[] png) throws IOException {
        File folder = new File(activity.getCacheDir(), FOLDER);
        if (!folder.isDirectory() && !folder.mkdirs()) {
            throw new IOException("The app's cache takes no folder for the picture to share.");
        }

        File picture = new File(folder, FILE);
        try (FileOutputStream file = new FileOutputStream(picture)) {
            file.write(png);
        }
        return picture;
    }
}
