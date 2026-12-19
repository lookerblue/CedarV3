// Intercept plain left clicks on modal links so they open the modal,
// while leaving modified clicks, middle clicks, and the context menu to the browser.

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
        const anchor = target?.closest('a[data-cd-users-modal-link]');
        if (!anchor || !root.contains(anchor)) {
            return;
        }

        const action = anchor.dataset.cdUsersModalLink;
        if (action === 'create') {
            event.preventDefault();
            dotNetRef.invokeMethodAsync('OpenCreateModal');
        } else if (action === 'edit') {
            const id = anchor.dataset.userId;
            if (!id) {
                return;
            }

            event.preventDefault();
            dotNetRef.invokeMethodAsync('OpenEditModal', id);
        }
    };

    const onVisibilityChange = () => {
        if (document.visibilityState === 'visible') {
            dotNetRef.invokeMethodAsync('RefreshFromTabActivation');
        }
    };

    root.addEventListener('click', onClick);
    document.addEventListener('visibilitychange', onVisibilityChange);

    root.__cdUsersModalCleanup = () => {
        root.removeEventListener('click', onClick);
        document.removeEventListener('visibilitychange', onVisibilityChange);
    };
}

export function detach(root) {
    if (root && root.__cdUsersModalCleanup) {
        root.__cdUsersModalCleanup();
    }
}
