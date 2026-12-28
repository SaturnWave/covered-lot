package com.google.android.gms.ads;

/** Stands in for Google's, of which the game asks for nothing but an ad. */
public class AdRequest {
    /** Google's own way to make one. */
    public static class Builder {
        public AdRequest build() {
            return new AdRequest();
        }
    }
}
