package com.saturnwave.deduce.billing;

import android.app.Activity;
import android.os.Handler;
import android.os.Looper;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClient.BillingResponseCode;
import com.android.billingclient.api.BillingClient.ProductType;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.ConsumeParams;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.PurchasesUpdatedListener;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;

import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.Collections;
import java.util.Currency;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * Speaks with Google Play for the game's shop (P15 item 6, Q236), through Google's billing library: what the products cost
 * this player, Google's own window, what the player has bought, and that they have what it brought. It decides nothing.
 * What Google says it passes on as a line of JSON, which the game reads (Core's GooglePlayAnswerJson lists them all), but
 * for a purchase that Google has not signed: that one it leaves out. It sends nothing to anybody but Google.
 *
 * <p>All of it runs on Android's main thread, whichever thread asks or answers, so nothing here is shared between two. The
 * game's own thread only hands its questions over.
 */
public final class GooglePlay implements PurchasesUpdatedListener, BillingClientStateListener {
    /** Hears all that Google Play says, on Android's main thread. */
    public interface Listener {
        void said(String answer);
    }

    /** What waits for the connection to Google Play, and is told whether there is one. */
    private interface Waiting {
        void goOn(boolean isConnected);
    }

    /** What an answer holds beside its first word. */
    private interface Contents {
        void writeInto(JSONObject answer) throws JSONException;
    }

    /** How long, in milliseconds, Google may take for an answer, or for the first connection, before it counts as silent. */
    private static final long PATIENCE = 30_000;

    private final Handler main = new Handler(Looper.getMainLooper());
    private final Activity activity;
    private final GoogleSignature google;
    private final Listener listener;
    private final BillingClient client;

    /** What waits for the first connection. */
    private final List<Waiting> waiting = new ArrayList<>();

    /** The products Google has given a price for, by name, as it gave them last. Its window opens at that price. */
    private final Map<String, ProductDetails> priced = new HashMap<>();

    /** Whether there has been a connection. Once there was, the billing library makes a new one itself when it needs one. */
    private boolean wasConnected;

    private final Runnable giveUpConnecting = () -> connected(false);

    /**
     * @param publicKey the app's public key at Google Play, as the Play Console shows it
     */
    public GooglePlay(Activity activity, String publicKey, Listener listener) {
        this.activity = activity;
        this.google = new GoogleSignature(publicKey);
        this.listener = listener;
        client = BillingClient.newBuilder(activity.getApplicationContext())
                .setListener(this)
                .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
                .enableAutoServiceReconnection()
                .build();
    }

    /** Asks what the products cost this player. One that Google does not sell them is missing from the answer. */
    public void askForPrices(int question, String[] products) {
        List<QueryProductDetailsParams.Product> asked = new ArrayList<>();
        for (String product : products) {
            asked.add(QueryProductDetailsParams.Product.newBuilder().setProductId(product).setProductType(ProductType.INAPP).build());
        }

        QueryProductDetailsParams query = QueryProductDetailsParams.newBuilder().setProductList(asked).build();
        ask(question, () -> client.queryProductDetailsAsync(query, (result, found) -> main.post(() -> {
            if (result.getResponseCode() == BillingResponseCode.OK) {
                sayPrices(question, found.getProductDetailsList());
            } else {
                saySilence(question);
            }
        })));
    }

    /** Asks for every purchase of the player's that is not used up. */
    public void askForPurchases(int question) {
        QueryPurchasesParams query = QueryPurchasesParams.newBuilder().setProductType(ProductType.INAPP).build();
        ask(question, () -> client.queryPurchasesAsync(query, (result, purchases) -> main.post(() -> {
            if (result.getResponseCode() == BillingResponseCode.OK) {
                say("purchases", answer -> answer.put("question", question).put("purchases", listOf(purchases)));
            } else {
                saySilence(question);
            }
        })));
    }

    /** Opens Google's window on the product. How it closes comes as news, or as one of the words for a window that sold nothing. */
    public void openWindow(String product) {
        main.post(() -> {
            ProductDetails details = priced.get(product);
            if (details == null) {
                say("closed");
                return;
            }

            BillingFlowParams sale = BillingFlowParams.newBuilder()
                    .setProductDetailsParamsList(Collections.singletonList(
                            BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(details).build()))
                    .build();
            BillingResult opened = client.launchBillingFlow(activity, sale);
            if (opened.getResponseCode() != BillingResponseCode.OK) {
                sayHowTheWindowClosed(opened, Collections.emptyList());
            }
        });
    }

    /**
     * Uses the purchase up, so that its product can be bought again. Google's answer matters to nobody: a purchase it has
     * not heard this of is in its next answer about all of them, and the game says it once more.
     */
    public void useUp(String purchase) {
        ConsumeParams params = ConsumeParams.newBuilder().setPurchaseToken(purchase).build();
        tellGoogle(() -> client.consumeAsync(params, (result, token) -> { }));
    }

    /** Tells Google that the player has what the purchase brought, which stays theirs. Its answer matters as little. */
    public void acknowledge(String purchase) {
        AcknowledgePurchaseParams params = AcknowledgePurchaseParams.newBuilder().setPurchaseToken(purchase).build();
        tellGoogle(() -> client.acknowledgePurchase(params, result -> { }));
    }

    /** Google's window has closed, or something became of a purchase while nobody asked. */
    @Override
    public void onPurchasesUpdated(BillingResult result, List<Purchase> purchases) {
        List<Purchase> all = purchases == null ? Collections.emptyList() : purchases;
        main.post(() -> sayHowTheWindowClosed(result, all));
    }

    @Override
    public void onBillingSetupFinished(BillingResult result) {
        main.post(() -> connected(result.getResponseCode() == BillingResponseCode.OK));
    }

    /** The billing library connects again by itself with the next question. */
    @Override
    public void onBillingServiceDisconnected() {
    }

    /** Puts the question to Google once there is a connection. Without one, or once its time is up, the answer is silence. */
    private void ask(int question, Runnable query) {
        main.postDelayed(() -> saySilence(question), PATIENCE);
        whenConnected(isConnected -> {
            if (isConnected) {
                query.run();
            } else {
                saySilence(question);
            }
        });
    }

    private void tellGoogle(Runnable word) {
        whenConnected(isConnected -> {
            if (isConnected) {
                word.run();
            }
        });
    }

    private void whenConnected(Waiting then) {
        main.post(() -> {
            if (wasConnected) {
                then.goOn(true);
                return;
            }

            waiting.add(then);
            if (waiting.size() == 1) {
                main.postDelayed(giveUpConnecting, PATIENCE);
                client.startConnection(this);
            }
        });
    }

    /** There is a connection, or none could be made: what waited for it goes on either way. The next question tries again. */
    private void connected(boolean isConnected) {
        main.removeCallbacks(giveUpConnecting);
        wasConnected |= isConnected;
        List<Waiting> all = new ArrayList<>(waiting);
        waiting.clear();
        for (Waiting one : all) {
            one.goOn(wasConnected);
        }
    }

    private void sayPrices(int question, List<ProductDetails> found) {
        List<ProductDetails> sold = new ArrayList<>();
        for (ProductDetails product : found) {
            if (product.getOneTimePurchaseOfferDetails() != null) {
                sold.add(product);
                priced.put(product.getProductId(), product);
            }
        }

        say("prices", answer -> {
            JSONArray prices = new JSONArray();
            for (ProductDetails product : sold) {
                ProductDetails.OneTimePurchaseOfferDetails offer = product.getOneTimePurchaseOfferDetails();
                prices.put(new JSONObject()
                        .put("product", product.getProductId())
                        .put("text", offer.getFormattedPrice())
                        .put("millionths", offer.getPriceAmountMicros())
                        .put("currency", offer.getPriceCurrencyCode())
                        .put("decimals", decimalsOf(offer.getPriceCurrencyCode())));
            }

            answer.put("question", question).put("prices", prices);
        });
    }

    private void saySilence(int question) {
        say("silence", answer -> answer.put("question", question));
    }

    private void sayHowTheWindowClosed(BillingResult result, List<Purchase> purchases) {
        switch (result.getResponseCode()) {
            case BillingResponseCode.OK:
                say("news", answer -> answer.put("purchases", listOf(purchases)));
                break;
            case BillingResponseCode.ITEM_ALREADY_OWNED:
                say("theirs-already");
                break;
            default:
                say("closed");
                break;
        }
    }

    /** The purchases as the game reads them. One that is paid counts only with Google's signature; one still to be paid brings nothing yet. */
    private JSONArray listOf(List<Purchase> purchases) throws JSONException {
        JSONArray list = new JSONArray();
        for (Purchase purchase : purchases) {
            boolean isPending = purchase.getPurchaseState() == Purchase.PurchaseState.PENDING;
            boolean isPaid = purchase.getPurchaseState() == Purchase.PurchaseState.PURCHASED
                    && google.isUnder(purchase.getOriginalJson(), purchase.getSignature());
            if (isPending || isPaid) {
                list.put(new JSONObject()
                        .put("product", purchase.getProducts().get(0))
                        .put("id", purchase.getPurchaseToken())
                        .put("state", isPending ? "pending" : purchase.isAcknowledged() ? "acknowledged" : "purchased"));
            }
        }

        return list;
    }

    /** How many decimals the currency has; -1 for one this phone does not know. */
    private static int decimalsOf(String currency) {
        try {
            return Currency.getInstance(currency).getDefaultFractionDigits();
        } catch (IllegalArgumentException unknown) {
            return -1;
        }
    }

    private void say(String word) {
        say(word, answer -> { });
    }

    private void say(String word, Contents contents) {
        JSONObject answer = new JSONObject();
        try {
            answer.put("says", word);
            contents.writeInto(answer);
        } catch (JSONException e) {
            throw new IllegalStateException("JSON takes every text and every whole number.", e);
        }

        listener.said(answer.toString());
    }
}
