// Shared helper for admin CRUD list pages.
// Plain left clicks on modal links open a modal; modified clicks, middle clicks,
// and the context menu are left to the browser.

export function attach(root, dotNetRef) {
    if (!root) {
        return;
    }

    const onClick = (event) => {
        if (event.defaultPrevented || event.button !== 0) {
            return;
        }

        if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
            return;
        }

        const target = event.target instanceof Element ? event.target : null;
        const anchor = target?.closest('a[data-cd-modal-link]');
        if (!anchor || !root.contains(anchor)) {
            return;
        }

        const action = anchor.dataset.cdModalLink;
        if (action === 'create') {
            event.preventDefault();
            dotNetRef.invokeMethodAsync('OpenModalFromLink', 'create', null);
        } else if (action === 'edit') {
            const id = anchor.dataset.itemId;
            if (!id) {
                return;
            }

            event.preventDefault();
            dotNetRef.invokeMethodAsync('OpenModalFromLink', 'edit', id);
        }
    };

    const onVisibilityChange = () => {
        if (document.visibilityState === 'visible') {
            dotNetRef.invokeMethodAsync('RefreshFromTabActivation');
        }
    };

    root.addEventListener('click', onClick);
    document.addEventListener('visibilitychange', onVisibilityChange);

    root.__cdAdminListCleanup = () => {
        root.removeEventListener('click', onClick);
        document.removeEventListener('visibilitychange', onVisibilityChange);
    };
}

export function detach(root) {
    if (root && root.__cdAdminListCleanup) {
        root.__cdAdminListCleanup();
    }
}
