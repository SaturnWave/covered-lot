package org.json;

/** Reads and writes the text of the stand-ins. It writes a slash with a backslash before it, as Android does. */
final class JsonText {
    private final String text;
    private int at;

    JsonText(String text) {
        this.text = text;
    }

    static String of(Object value) {
        if (value instanceof String string) {
            return quoted(string);
        }

        StringBuilder written = new StringBuilder();
        if (value instanceof JSONObject object) {
            object.members.forEach((name, member) -> written.append(written.isEmpty() ? "" : ",").append(quoted(name)).append(':').append(of(member)));
            return "{" + written + "}";
        }

        if (value instanceof JSONArray array) {
            array.items.forEach(item -> written.append(written.isEmpty() ? "" : ",").append(of(item)));
            return "[" + written + "]";
        }

        return value.toString();
    }

    Object read() throws JSONException {
        switch (next()) {
            case '{':
                return object();
            case '[':
                return array();
            case '"':
                return string();
            default:
                return word();
        }
    }

    private static String quoted(String string) {
        return "\"" + string.replace("\\", "\\\\").replace("\"", "\\\"").replace("/", "\\/") + "\"";
    }

    private JSONObject object() throws JSONException {
        JSONObject object = new JSONObject();
        at++;
        while (next() != '}') {
            String name = string();
            take(':');
            object.put(name, read());
            passComma();
        }

        at++;
        return object;
    }

    private JSONArray array() throws JSONException {
        JSONArray array = new JSONArray();
        at++;
        while (next() != ']') {
            array.put(read());
            passComma();
        }

        at++;
        return array;
    }

    private String string() throws JSONException {
        take('"');
        StringBuilder read = new StringBuilder();
        while (text.charAt(at) != '"') {
            if (text.charAt(at) == '\\') {
                at++;
            }

            read.append(text.charAt(at));
            at++;
        }

        at++;
        return read.toString();
    }

    private Object word() {
        int from = at;
        while (at < text.length() && ",]} ".indexOf(text.charAt(at)) < 0) {
            at++;
        }

        String word = text.substring(from, at);
        return word.equals("true") || word.equals("false") ? (Object) Boolean.valueOf(word) : (Object) Long.valueOf(word);
    }

    private void passComma() throws JSONException {
        if (next() == ',') {
            at++;
        }
    }

    private void take(char expected) throws JSONException {
        if (next() != expected) {
            throw new JSONException("There is no " + expected + " at " + at + ".");
        }

        at++;
    }

    private char next() throws JSONException {
        while (at < text.length() && text.charAt(at) == ' ') {
            at++;
        }

        if (at == text.length()) {
            throw new JSONException("The text ends too early.");
        }

        return text.charAt(at);
    }
}
