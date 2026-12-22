mergeInto(LibraryManager.library, {
    VikingBind: function (name) {
        var receiver = UTF8ToString(name);
        var platform = window["VikingPlatform"];
        if (!platform) {
            return 0;
        }
        return platform["bind"](function (eventName, value) {
            SendMessage(receiver, eventName, value ? "1" : "0");
        }) ? 1 : 0;
    },

    VikingMenuReady: function () {
        var platform = window["VikingPlatform"];
        if (platform) {
            platform["menuReady"]();
        }
    },

    VikingCanOfferHeal: function () {
        var platform = window["VikingPlatform"];
        return platform && platform["canOfferHeal"]() ? 1 : 0;
    },

    VikingOfferHeal: function () {
        window["VikingPlatform"]["offerHeal"]();
    }
});
