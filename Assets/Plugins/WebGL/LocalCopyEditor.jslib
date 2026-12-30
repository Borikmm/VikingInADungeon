mergeInto(LibraryManager.library, {
    VikingCopyValues: function () {
        var client = window["VikingCopy"];
        if (!client) return 0;
        var values = client["values"]();
        if (!values) return 0;
        var size = lengthBytesUTF8(values) + 1;
        var buffer = _malloc(size);
        stringToUTF8(values, buffer, size);
        return buffer;
    },
    VikingCopyBegin: function (target) {
        var receiver = UTF8ToString(target);
        return window["VikingCopy"]["begin"](function (method, argument) {
            SendMessage(receiver, method, argument);
        });
    },
    VikingCopyPicked: function (key, text, size, color) {
        window["VikingCopy"]["picked"](UTF8ToString(key), UTF8ToString(text), size, UTF8ToString(color));
    }
});
