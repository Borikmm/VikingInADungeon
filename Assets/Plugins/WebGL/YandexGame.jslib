mergeInto(LibraryManager.library, {
    VikingTutorial: function (active) {
        document.getElementById("save-state").toggleAttribute("data-tutorial", !!active);
    },

    VikingLanguage: function () {
        var platform = window["VikingPlatform"];
        if (!platform) return 0;
        var language = platform["language"];
        var size = lengthBytesUTF8(language) + 1;
        var result = _malloc(size);
        stringToUTF8(language, result, size);
        return result;
    },

    VikingSwitchLanguage: function (code) {
        var platform = window["VikingPlatform"];
        if (platform) platform["switchLanguage"](UTF8ToString(code));
    },

    VikingCloudSlot: function () {
        var cloud = window["VikingCloud"];
        var slot = cloud && cloud["slot"]();
        if (!slot) return 0;
        var size = lengthBytesUTF8(slot) + 1;
        var result = _malloc(size);
        stringToUTF8(slot, result, size);
        return result;
    },

    VikingCloudRestore: function (profiles) {
        var cloud = window["VikingCloud"];
        var selected = cloud && cloud["restore"](UTF8ToString(profiles));
        if (!selected) return 0;
        var size = lengthBytesUTF8(selected) + 1;
        var result = _malloc(size);
        stringToUTF8(selected, result, size);
        return result;
    },

    VikingCloudChanged: function (key, json) {
        var cloud = window["VikingCloud"];
        if (cloud) cloud["changed"](UTF8ToString(key), UTF8ToString(json));
    },

    VikingBind: function (name) {
        var receiver = UTF8ToString(name);
        var platform = window["VikingPlatform"];
        if (!platform) {
            return 0;
        }
        return platform["bind"](function (eventName, value) {
            SendMessage(receiver, eventName, typeof value === "string" ? value : value ? "1" : "0");
        }, function () {
            return new Promise(function (resolve, reject) {
                FS.syncfs(false, function (error) { if (error) reject(error); else resolve(); });
            });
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

    VikingPublish: function (score, hero, gold) {
        window["VikingPlatform"]["publish"](score, hero, gold);
    },

    VikingLegends: function (request, login, gold) {
        window["VikingPlatform"]["legends"](request, login, gold);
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
