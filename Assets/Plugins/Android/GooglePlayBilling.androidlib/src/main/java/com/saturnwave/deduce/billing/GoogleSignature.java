package com.saturnwave.deduce.billing;

import android.util.Base64;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.KeyFactory;
import java.security.PublicKey;
import java.security.Signature;
import java.security.spec.X509EncodedKeySpec;

/**
 * Google Play's signature under a purchase, which only Google can write: with it the game tells a real purchase from one
 * that something on the phone made up in Google's place.
 */
final class GoogleSignature {
    private final PublicKey key;

    /**
     * @param publicKey the app's public key at Google Play, as the Play Console shows it
     * @throws IllegalArgumentException for a text that is no such key
     */
    GoogleSignature(String publicKey) {
        try {
            key = KeyFactory.getInstance("RSA").generatePublic(new X509EncodedKeySpec(Base64.decode(publicKey, Base64.DEFAULT)));
        } catch (GeneralSecurityException e) {
            throw new IllegalArgumentException("This is no public key of Google Play's.", e);
        }
    }

    /** Whether the text is as Google signed it. A signature that cannot even be read is not Google's. */
    boolean isUnder(String text, String signature) {
        try {
            Signature check = Signature.getInstance("SHA1withRSA");
            check.initVerify(key);
            check.update(text.getBytes(StandardCharsets.UTF_8));
            return check.verify(Base64.decode(signature, Base64.DEFAULT));
        } catch (GeneralSecurityException | IllegalArgumentException e) {
            return false;
        }
    }
}
