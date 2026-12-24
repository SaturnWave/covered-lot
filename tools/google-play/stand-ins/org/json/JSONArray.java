package org.json;

import java.util.ArrayList;
import java.util.List;

/** Stands in for Android's, as far as Google's classes and the library use it. */
public class JSONArray {
    final List<Object> items = new ArrayList<>();

    public JSONArray put(Object item) {
        items.add(item);
        return this;
    }

    public int length() {
        return items.size();
    }

    public String getString(int index) {
        return items.get(index).toString();
    }

    public String optString(int index) {
        return getString(index);
    }

    public JSONObject getJSONObject(int index) {
        return (JSONObject) items.get(index);
    }

    public JSONObject optJSONObject(int index) {
        return items.get(index) instanceof JSONObject ? (JSONObject) items.get(index) : null;
    }

    @Override
    public String toString() {
        return JsonText.of(this);
    }
}
