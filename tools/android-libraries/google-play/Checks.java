import android.app.Activity;
import android.os.MainThread;

import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClient.BillingResponseCode;
import com.android.billingclient.api.Purchase;
import com.saturnwave.deduce.billing.GooglePlay;

import org.json.JSONException;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.KeyPair;
import java.security.KeyPairGenerator;
import java.security.Signature;
import java.util.ArrayList;
import java.util.Base64;
import java.util.List;

/**
 * Plays GooglePlay.java on this machine, which holds no Android: against a make-believe Google Play, with Google's own
 * classes for products and purchases and keys made for the run. tools/check-android-libraries.sh runs it.
 */
public final class Checks {
    private static final long PATIENCE = 30_000;

    /** What the library said since it was last asked. */
    private final List<String> said = new ArrayList<>();

    private final KeyPair googles;
    private final KeyPair others;
    private GooglePlay play;
    private BillingClient google;
    private int faults;

    private Checks() throws GeneralSecurityException {
        KeyPairGenerator maker = KeyPairGenerator.getInstance("RSA");
        maker.initialize(2048);
        googles = maker.generateKeyPair();
        others = maker.generateKeyPair();
    }

    public static void main(String[] arguments) throws GeneralSecurityException {
        Checks checks = new Checks();
        checks.pricesAreGivenAsGoogleHasThem();
        checks.onlyWhatGoogleSignedCountsAsPaid();
        checks.theWindowOpensAtAPriceAndItsEndIsTold();
        checks.whatThePlayerHasIsTold();
        checks.withoutAConnectionThereIsSilenceAndTheNextQuestionTriesAgain();
        checks.anErrorAndAnAnswerThatStaysAwayAreSilence();
        checks.aTextThatIsNoKeyIsRefused();
        System.out.println(checks.faults == 0 ? "every check held" : checks.faults + " faults");
        System.exit(checks.faults == 0 ? 0 : 1);
    }

    private void pricesAreGivenAsGoogleHasThem() {
        start("prices are given as Google has them, over one connection");
        play.askForPrices(1, new String[] {"gold_small", "remove_ads", "gold_large", "gold_huge", "starter_pack"});
        play.askForPurchases(2);
        MainThread.letGoBy(0);
        asked("connect", "prices", "purchases");
        says(
                "{'says':'prices','question':1,'prices':["
                        + "{'product':'gold_small','text':'$1.99','millionths':1990000,'currency':'USD','decimals':2},"
                        + "{'product':'remove_ads','text':'4,99\u00a0\u20ac','millionths':4990000,'currency':'EUR','decimals':2},"
                        + "{'product':'gold_large','text':'\u00a51,500','millionths':1500000000,'currency':'JPY','decimals':0},"
                        + "{'product':'gold_huge','text':'1 Q','millionths':1000000,'currency':'QQQ','decimals':-1}]}",
                "{'says':'purchases','question':2,'purchases':[]}");
        play.askForPurchases(3);
        MainThread.letGoBy(0);
        asked("connect", "prices", "purchases", "purchases");
    }

    private void onlyWhatGoogleSignedCountsAsPaid() throws GeneralSecurityException {
        start("only what Google signed counts as paid; what is still to be paid brings nothing yet, so it needs no signature");
        google.purchases.add(purchase("starter_pack", "a", Paid.AND_ACKNOWLEDGED, googles));
        google.purchases.add(purchase("gold_small", "b", Paid.YES, googles));
        google.purchases.add(purchase("gold_huge", "c", Paid.NOT_YET, others));
        google.purchases.add(purchase("gold_large", "under another's key", Paid.YES, others));
        google.purchases.add(purchaseOf(json("gold_large", "under none", Paid.YES), ""));
        google.purchases.add(purchaseOf(json("gold_huge", "d", Paid.YES), signature(json("gold_small", "d", Paid.YES), googles)));
        play.askForPurchases(1);
        MainThread.letGoBy(0);
        says("{'says':'purchases','question':1,'purchases':["
                + "{'product':'starter_pack','id':'a','state':'acknowledged'},"
                + "{'product':'gold_small','id':'b','state':'purchased'},"
                + "{'product':'gold_huge','id':'c','state':'pending'}]}");
    }

    private void theWindowOpensAtAPriceAndItsEndIsTold() throws GeneralSecurityException {
        start("Google's window opens at a price it gave, and how it closes is told");
        play.openWindow("gold_small");
        MainThread.letGoBy(0);
        asked();
        says("{'says':'closed'}");

        play.askForPrices(1, new String[] {"gold_small"});
        MainThread.letGoBy(0);
        said.clear();
        play.openWindow("gold_small");
        MainThread.letGoBy(0);
        asked("connect", "prices", "window");
        says();
        closes(BillingResponseCode.OK, List.of(purchase("gold_small", "e", Paid.YES, googles)), "{'says':'news','purchases':[{'product':'gold_small','id':'e','state':'purchased'}]}");
        closes(BillingResponseCode.OK, List.of(purchase("gold_small", "f", Paid.YES, others)), "{'says':'news','purchases':[]}");
        closes(BillingResponseCode.OK, null, "{'says':'news','purchases':[]}");
        closes(BillingResponseCode.USER_CANCELED, null, "{'says':'closed'}");
        closes(BillingResponseCode.ITEM_ALREADY_OWNED, null, "{'says':'theirs-already'}");

        google.window = BillingResponseCode.DEVELOPER_ERROR;
        play.openWindow("gold_small");
        MainThread.letGoBy(0);
        check("a window that does not open is closed", said.contains(line("{'says':'closed'}")) && said.stream().distinct().count() == 1);
    }

    private void whatThePlayerHasIsTold() {
        start("Google is told what the player has");
        play.useUp("b");
        play.acknowledge("a");
        MainThread.letGoBy(0);
        asked("connect", "use up b", "acknowledge a");
        says();
    }

    private void withoutAConnectionThereIsSilenceAndTheNextQuestionTriesAgain() {
        start("without a connection there is silence at once, and the next question tries again");
        google.connection = BillingResponseCode.BILLING_UNAVAILABLE;
        play.askForPrices(1, new String[] {"gold_small"});
        play.useUp("b");
        MainThread.letGoBy(0);
        asked("connect");
        says("{'says':'silence','question':1}");
        google.connection = BillingResponseCode.OK;
        play.askForPurchases(2);
        MainThread.letGoBy(0);
        asked("connect", "connect", "purchases");
        says("{'says':'purchases','question':2,'purchases':[]}");

        start("a connection that stays away is silence once Google's time is up, and the next question tries again");
        google.connection = null;
        play.askForPurchases(1);
        MainThread.letGoBy(PATIENCE - 1);
        says();
        MainThread.letGoBy(1);
        check("silence", said.contains(line("{'says':'silence','question':1}")) && said.stream().distinct().count() == 1);
        said.clear();
        google.connection = BillingResponseCode.OK;
        play.askForPurchases(2);
        MainThread.letGoBy(0);
        asked("connect", "connect", "purchases");
        says("{'says':'purchases','question':2,'purchases':[]}");
    }

    private void anErrorAndAnAnswerThatStaysAwayAreSilence() {
        start("an error is silence");
        google.answer = BillingResponseCode.NETWORK_ERROR;
        play.askForPrices(1, new String[] {"gold_small"});
        play.askForPurchases(2);
        MainThread.letGoBy(0);
        says("{'says':'silence','question':1}", "{'says':'silence','question':2}");

        start("an answer that stays away is silence once Google's time is up");
        google.answer = null;
        play.askForPrices(1, new String[] {"gold_small"});
        play.askForPurchases(2);
        MainThread.letGoBy(PATIENCE - 1);
        says();
        MainThread.letGoBy(1);
        says("{'says':'silence','question':1}", "{'says':'silence','question':2}");
    }

    private void aTextThatIsNoKeyIsRefused() {
        System.out.println("- a text that is no key is refused");
        boolean isRefused = false;
        try {
            new GooglePlay(new Activity(), "bm8ga2V5", answer -> { });
        } catch (IllegalArgumentException expected) {
            isRefused = true;
        }

        check("the text is refused", isRefused);
    }

    /** Begins a check with a library of its own, for which Google sells four products, one of them in a currency no phone knows. */
    private void start(String what) {
        System.out.println("- " + what);
        MainThread.clear();
        said.clear();
        String key = Base64.getEncoder().encodeToString(googles.getPublic().getEncoded());
        play = new GooglePlay(new Activity(), key, answer -> {
            check("it speaks on the main thread", MainThread.isRunning());
            said.add(answer);
        });
        google = BillingClient.made();
        google.sold.put("gold_small", product("gold_small", "$1.99", 1_990_000, "USD"));
        google.sold.put("remove_ads", product("remove_ads", "4,99\u00a0\u20ac", 4_990_000, "EUR"));
        google.sold.put("gold_large", product("gold_large", "\u00a51,500", 1_500_000_000, "JPY"));
        google.sold.put("gold_huge", product("gold_huge", "1 Q", 1_000_000, "QQQ"));
    }

    private void closes(int code, List<Purchase> bought, String line) {
        google.windowCloses(code, bought);
        MainThread.letGoBy(0);
        says(line);
    }

    /** How far a purchase has come. */
    private enum Paid {
        NOT_YET, YES, AND_ACKNOWLEDGED
    }

    private static Purchase purchase(String product, String token, Paid paid, KeyPair signedWith) throws GeneralSecurityException {
        String json = json(product, token, paid);
        return purchaseOf(json, signature(json, signedWith));
    }

    /** A purchase as Google's own class reads it. */
    private static Purchase purchaseOf(String json, String signature) {
        try {
            return new Purchase(json, signature);
        } catch (JSONException e) {
            throw new IllegalStateException("The checks write JSON.", e);
        }
    }

    /** A purchase in Google's own JSON, where the state 4 is one still to be paid. */
    private static String json(String product, String token, Paid paid) {
        return line("{'orderId':'an order','packageName':'the game','productId':'" + product + "','purchaseTime':1,'purchaseState':" + (paid == Paid.NOT_YET ? 4 : 0)
                + ",'purchaseToken':'") + token + line("','quantity':1,'acknowledged':" + (paid == Paid.AND_ACKNOWLEDGED) + "}");
    }

    /** A product in Google's own JSON. */
    private static String product(String name, String price, long millionths, String currency) {
        String offer = "{'priceAmountMicros':" + millionths + ",'priceCurrencyCode':'" + currency + "','formattedPrice':'" + price + "','offerIdToken':'an offer'}";
        return line("{'productId':'" + name + "','type':'inapp','title':'a title','name':'a name','description':'','skuDetailsToken':'a token',"
                + "'oneTimePurchaseOfferDetails':" + offer + ",'oneTimePurchaseOfferDetailsList':[" + offer + "]}");
    }

    private static String signature(String text, KeyPair with) throws GeneralSecurityException {
        Signature signature = Signature.getInstance("SHA1withRSA");
        signature.initSign(with.getPrivate());
        signature.update(text.getBytes(StandardCharsets.UTF_8));
        return Base64.getEncoder().encodeToString(signature.sign());
    }

    private void asked(String... expected) {
        check("Google was asked for " + google.calls + ", not " + List.of(expected), google.calls.equals(List.of(expected)));
    }

    /** The library said these lines, and no other, since it was last asked. */
    private void says(String... expected) {
        List<String> lines = List.of(expected).stream().map(Checks::line).toList();
        check("it said " + said + ", not " + lines, said.equals(lines));
        said.clear();
    }

    /** The checks write JSON with single quotes, which are easier to read here. */
    private static String line(String json) {
        return json.replace('\'', '"');
    }

    private void check(String what, boolean holds) {
        if (!holds) {
            faults++;
            System.out.println("  FAULT  " + what);
        }
    }
}
