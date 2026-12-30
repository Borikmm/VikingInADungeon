mergeInto(LibraryManager.library, {
    VikingBind: function (name) {
        var receiver = UTF8ToString(name);
        var platform = window["VikingPlatform"];
        if (!platform) {
            return 0;
        }
        return platform["bind"](function (eventName, value) {
            SendMessage(receiver, eventName, typeof value === "string" ? value : value ? "1" : "0");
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

    VikingPublish: function (score, hero, developer, gold) {
        window["VikingPlatform"]["publish"](score, hero, developer, gold);
    },

    VikingLegends: function (request, login, developer, gold) {
        window["VikingPlatform"]["legends"](request, login, developer, gold);
    },

    VikingCatalog: function () {
        window["VikingPlatform"]["catalog"]();
    },

    VikingPurchase: function (id) {
        window["VikingPlatform"]["purchase"](UTF8ToString(id));
    },

    VikingSaved: function (token, success, gold, gems) {
        var key = UTF8ToString(token);
        var done = function (error) {
            window["VikingPlatform"]["saved"](key, !error, gold, gems);
        };
        if (!success) {
            done(true);
            return;
        }
        try { FS.syncfs(false, done); }
        catch (error) { done(error); }
    },

    VikingOfferHeal: function () {
        window["VikingPlatform"]["offerHeal"]();
    }
});
