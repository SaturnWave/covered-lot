package android.text;

/** Stands in for Android's, of which Google's classes for products and purchases use this much. */
public final class TextUtils {
    private TextUtils() {
    }

    public static boolean isEmpty(CharSequence text) {
        return text == null || text.length() == 0;
    }

    public static boolean equals(CharSequence one, CharSequence other) {
        return one == null ? other == null : other != null && one.toString().equals(other.toString());
    }
}
