package android.util;

/** Stands in for Android's, which passes over line ends as this one does. */
public final class Base64 {
    public static final int DEFAULT = 0;

    private Base64() {
    }

    public static byte[] decode(String text, int flags) {
        return java.util.Base64.getMimeDecoder().decode(text);
    }
}
