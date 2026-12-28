package org.json;

import java.util.LinkedHashMap;
import java.util.Map;

/** Stands in for Android's, as far as Google's classes and the library use it. */
public class JSONObject {
    final Map<String, Object> members = new LinkedHashMap<>();

    public JSONObject() {
    }

    public JSONObject(String text) throws JSONException {
        if (!(new JsonText(text).read() instanceof JSONObject object)) {
            throw new JSONException("The text holds no object.");
        }

        members.putAll(object.members);
    }

    public JSONObject put(String name, Object value) {
        members.put(name, value);
        return this;
    }

    public JSONObject put(String name, int value) {
        return put(name, (Object) value);
    }

    public JSONObject put(String name, long value) {
        return put(name, (Object) value);
    }

    public boolean has(String name) {
        return members.containsKey(name);
    }

    public String optString(String name) {
        return optString(name, "");
    }

    public String optString(String name, String other) {
        return has(name) ? members.get(name).toString() : other;
    }

    public long optLong(String name) {
        return members.get(name) instanceof Long number ? number : 0;
    }

    public int optInt(String name) {
        return optInt(name, 0);
    }

    public int optInt(String name, int other) {
        return members.get(name) instanceof Long number ? number.intValue() : other;
    }

    public boolean optBoolean(String name) {
        return optBoolean(name, false);
    }

    public boolean optBoolean(String name, boolean other) {
        return members.get(name) instanceof Boolean value ? value : other;
    }

    public JSONArray optJSONArray(String name) {
        return members.get(name) instanceof JSONArray array ? array : null;
    }

    public JSONObject optJSONObject(String name) {
        return members.get(name) instanceof JSONObject object ? object : null;
    }

    @Override
    public String toString() {
        return JsonText.of(this);
    }
}
