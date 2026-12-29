mergeInto(LibraryManager.library, {
    VikingReducedMotion: function () {
        return typeof window !== 'undefined' && window.matchMedia &&
            window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0;
    }
});
