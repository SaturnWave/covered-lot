package com.android.billingclient.api;

import android.app.Activity;
import android.content.Context;
import android.os.MainThread;

import java.lang.reflect.Constructor;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Stands in for the client of Google's billing library: a make-believe Google Play, which answers as the checks tell it to,
 * and on a thread of its own as Google's does. All other classes of the billing library are Google's own.
 */
public final class BillingClient {
    /** The client the library under test made last. */
    private static BillingClient made;

    /** What was asked of Google, in order. */
    public final List<String> calls = new ArrayList<>();

    /** What Google sells, by name: each product as Google's own JSON. */
    public final Map<String, String> sold = new LinkedHashMap<>();

    /** The player's purchases that are there. */
    public final List<Purchase> purchases = new ArrayList<>();

    /** How Google answers the connection and the questions, as a response code; null when it does not answer. */
    public Integer connection = BillingResponseCode.OK;
    public Integer answer = BillingResponseCode.OK;

    /** How Google answers the wish to open its window. */
    public int window = BillingResponseCode.OK;

    private PurchasesUpdatedListener listener;

    private BillingClient() {
    }

    public static BillingClient made() {
        return made;
    }

    public static Builder newBuilder(Context context) {
        return new Builder();
    }

    public void startConnection(BillingClientStateListener connected) {
        called("connect");
        if (connection != null) {
            BillingResult result = result(connection);
            MainThread.elsewhere(() -> connected.onBillingSetupFinished(result));
        }
    }

    public void queryProductDetailsAsync(QueryProductDetailsParams query, ProductDetailsResponseListener answered) {
        called("prices");
        if (answer != null) {
            List<ProductDetails> found = answer == BillingResponseCode.OK ? details() : new ArrayList<>();
            BillingResult result = result(answer);
            MainThread.elsewhere(() -> answered.onProductDetailsResponse(result, QueryProductDetailsResult.create(found, new ArrayList<>())));
        }
    }

    public void queryPurchasesAsync(QueryPurchasesParams query, PurchasesResponseListener answered) {
        called("purchases");
        if (answer != null) {
            List<Purchase> found = answer == BillingResponseCode.OK ? new ArrayList<>(purchases) : new ArrayList<>();
            BillingResult result = result(answer);
            MainThread.elsewhere(() -> answered.onQueryPurchasesResponse(result, found));
        }
    }

    public BillingResult launchBillingFlow(Activity activity, BillingFlowParams sale) {
        called("window");
        if (window != BillingResponseCode.OK) {
            windowCloses(window, null);
        }

        return result(window);
    }

    public void consumeAsync(ConsumeParams consumed, ConsumeResponseListener answered) {
        called("use up " + consumed.getPurchaseToken());
        MainThread.elsewhere(() -> answered.onConsumeResponse(result(BillingResponseCode.OK), consumed.getPurchaseToken()));
    }

    public void acknowledgePurchase(AcknowledgePurchaseParams acknowledged, AcknowledgePurchaseResponseListener answered) {
        called("acknowledge " + acknowledged.getPurchaseToken());
        MainThread.elsewhere(() -> answered.onAcknowledgePurchaseResponse(result(BillingResponseCode.OK)));
    }

    /** Google's window closes, or something becomes of a purchase while nobody asks. */
    public void windowCloses(int code, List<Purchase> bought) {
        MainThread.elsewhere(() -> listener.onPurchasesUpdated(result(code), bought));
    }

    private static BillingResult result(int code) {
        return BillingResult.newBuilder().setResponseCode(code).build();
    }

    /** Google's client asks for its main thread to open the window, and the library promises it for every call. */
    private void called(String what) {
        if (!MainThread.isRunning()) {
            throw new IllegalStateException("Android's main thread did not ask Google: " + what + ".");
        }

        calls.add(what);
    }

    /** The products as the billing library has them, whose own constructor reads Google's JSON. */
    private List<ProductDetails> details() {
        List<ProductDetails> details = new ArrayList<>();
        try {
            Constructor<ProductDetails> read = ProductDetails.class.getDeclaredConstructor(String.class);
            read.setAccessible(true);
            for (String json : sold.values()) {
                details.add(read.newInstance(json));
            }
        } catch (ReflectiveOperationException e) {
            throw new IllegalStateException("The billing library reads its products in another way now.", e);
        }

        return details;
    }

    /** Google's response codes, as far as the library under test and the checks name them. */
    public interface BillingResponseCode {
        int OK = 0;
        int USER_CANCELED = 1;
        int BILLING_UNAVAILABLE = 3;
        int DEVELOPER_ERROR = 5;
        int ITEM_ALREADY_OWNED = 7;
        int NETWORK_ERROR = 12;
    }

    public interface ProductType {
        String INAPP = "inapp";
    }

    public static final class Builder {
        private final BillingClient client = new BillingClient();
        private boolean takesPending;
        private boolean connectsAgain;

        public Builder setListener(PurchasesUpdatedListener listener) {
            client.listener = listener;
            return this;
        }

        public Builder enablePendingPurchases(PendingPurchasesParams pending) {
            takesPending = true;
            return this;
        }

        public Builder enableAutoServiceReconnection() {
            connectsAgain = true;
            return this;
        }

        public BillingClient build() {
            if (client.listener == null || !takesPending || !connectsAgain) {
                throw new IllegalStateException("The client needs a listener, pending purchases and the reconnection.");
            }

            made = client;
            return client;
        }
    }
}
