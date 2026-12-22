mergeInto(LibraryManager.library, {
    LuckyTrioSetModal: function (open) {
        document.dispatchEvent(new CustomEvent('lucky-trio-modal', { detail: !!open }));
    }
});
