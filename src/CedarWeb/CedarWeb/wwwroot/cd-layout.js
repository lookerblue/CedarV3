// ============================================================================
// Cedar layout framework - menu interaction
// State is reflected through CSS classes on the DOM (cd-*).
// Second-level menus are shown as floating bubbles (popovers) positioned with
// `position: fixed`, which lets them escape the sidebar's overflow clipping.
// Event delegation on `document` keeps this working across Blazor's enhanced
// navigation, which re-renders the layout markup without a full load.
// ============================================================================
(function () {
    'use strict';

    var ACTIVE = 'cd-active';
    var OPEN = 'cd-open';
    var COLLAPSED = 'cd-sidebar-collapsed';
    var COLLAPSED_STORAGE_KEY = 'cd-sidebar-collapsed';
    var GAP = 0; // bubble sits flush with the sidebar so hovering into it is seamless

    function closest(el, selector) {
        if (!el || typeof el.closest !== 'function') {
            return null;
        }
        return el.closest(selector);
    }

    function findPage(el) {
        return closest(el, '.cd-page') || document.querySelector('.cd-page');
    }

    function readCollapsedState() {
        try {
            return window.localStorage.getItem(COLLAPSED_STORAGE_KEY) === '1';
        } catch (e) {
            return false;
        }
    }

    function writeCollapsedState(collapsed) {
        try {
            window.localStorage.setItem(COLLAPSED_STORAGE_KEY, collapsed ? '1' : '0');
        } catch (e) {
            // Ignore storage failures (e.g. private browsing).
        }
    }

    // Re-applies the persisted collapsed state to the current DOM. Called on
    // initial load and after each enhanced navigation, because Blazor replaces
    // the layout markup (losing the JS-applied class) on navigation.
    function applyCollapsedState() {
        var page = document.querySelector('.cd-page');
        if (page) {
            page.classList.toggle(COLLAPSED, readCollapsedState());
        }
    }

    function closeSubmenu(item) {
        item.classList.remove(OPEN);
    }

    function closeAllSubmenus(except) {
        var opens = document.querySelectorAll('.cd-menu-item.cd-open');
        for (var i = 0; i < opens.length; i++) {
            if (opens[i] !== except) {
                opens[i].classList.remove(OPEN);
            }
        }
    }

    function positionSubmenu(item, sub) {
        var rect = item.getBoundingClientRect();
        sub.style.left = (rect.right + GAP) + 'px';
        sub.style.top = rect.top + 'px';

        // Keep the bubble inside the viewport vertically.
        var subRect = sub.getBoundingClientRect();
        var bottomOverflow = (rect.top + subRect.height) - window.innerHeight;
        if (bottomOverflow > 0) {
            sub.style.top = Math.max(8, rect.top - bottomOverflow - 8) + 'px';
        }
    }

    function openSubmenu(item) {
        closeAllSubmenus(item);
        var sub = item.querySelector(':scope > .cd-menu-sub');
        if (!sub) {
            return;
        }
        item.classList.add(OPEN);
        positionSubmenu(item, sub);
    }

    function deactivateMenus() {
        var menus = document.querySelectorAll('.cd-menu');
        for (var i = 0; i < menus.length; i++) {
            menus[i].classList.remove(ACTIVE);
        }
        closeAllSubmenus(null);
    }

    function closeUserMenus() {
        var items = document.querySelectorAll('.cd-user.cd-open');
        for (var i = 0; i < items.length; i++) {
            items[i].classList.remove(OPEN);
        }
    }

    function positionUserMenu(user, menu) {
        var rect = user.getBoundingClientRect();
        menu.style.left = rect.left + 'px';
        menu.style.bottom = (window.innerHeight - rect.top + 8) + 'px';

        // Keep the bubble inside the viewport horizontally.
        var menuRect = menu.getBoundingClientRect();
        var rightOverflow = (rect.left + menuRect.width) - window.innerWidth;
        if (rightOverflow > 0) {
            menu.style.left = Math.max(8, rect.left - rightOverflow - 8) + 'px';
        }
    }

    function openUserMenu(user) {
        closeUserMenus();
        var menu = user.querySelector(':scope > .cd-user-menu');
        if (!menu) {
            return;
        }
        user.classList.add(OPEN);
        positionUserMenu(user, menu);
    }

    // ------------------------------------------------------------------ Click
    document.addEventListener('click', function (e) {
        var target = e.target;
        if (!target || typeof target.closest !== 'function') {
            return;
        }

        // Sidebar toggle inside the sidebar top: collapse/expand (icon-only).
        var sidebarToggle = closest(target, '.cd-sidebar-toggle');
        if (sidebarToggle) {
            var page = findPage(sidebarToggle);
            if (page) {
                var collapsed = !page.classList.contains(COLLAPSED);
                page.classList.toggle(COLLAPSED, collapsed);
                writeCollapsedState(collapsed);
            }
            deactivateMenus();
            closeUserMenus();
            return;
        }

        // Logged-in user chip in the sidebar bottom: toggle its popup.
        var userChip = closest(target, '.cd-user');
        if (userChip) {
            if (closest(target, '.cd-user-menu')) {
                // Clicked a menu item; let the link/form proceed and close the popup.
                closeUserMenus();
            }
            else if (userChip.classList.contains(OPEN)) {
                userChip.classList.remove(OPEN);
            }
            else {
                openUserMenu(userChip);
            }
            return;
        }

        var menu = closest(target, '.cd-menu');
        if (menu) {
            var link = closest(target, '.cd-menu-link');
            var subLink = closest(target, '.cd-menu-sub-link');
            var item = closest(target, '.cd-menu-item');

            // First-level item that owns a submenu: activate the menu and open
            // its bubble. It never triggers navigation. Clicking again toggles it.
            if (link && item && item.getAttribute('data-has-children') === 'true') {
                if (item.classList.contains(OPEN)) {
                    closeSubmenu(item);
                } else {
                    menu.classList.add(ACTIVE);
                    openSubmenu(item);
                }
                return;
            }

            // Leaf first-level item or second-level item: navigation proceeds,
            // so deactivate the menu afterwards.
            if ((link && item) || subLink) {
                deactivateMenus();
            }

            // Any other click inside the menu container leaves state untouched.
            return;
        }

        // Click outside the menu container: deactivate the menu and close popups.
        deactivateMenus();
        closeUserMenus();
    });

    // ------------------------------------------------------------------ Hover
    // mouseover/mouseout bubble, so delegation works for the fixed-position
    // submenu even though it visually leaves the sidebar.
    document.addEventListener('mouseover', function (e) {
        var item = closest(e.target, '.cd-menu-item[data-has-children="true"]');
        if (!item || item.classList.contains(OPEN)) {
            return;
        }
        var menu = item.closest('.cd-menu');
        if (!menu || !menu.classList.contains(ACTIVE)) {
            return;
        }
        openSubmenu(item);
    });

    document.addEventListener('mouseout', function (e) {
        var item = closest(e.target, '.cd-menu-item[data-has-children="true"]');
        if (!item) {
            return;
        }
        var toEl = e.relatedTarget;
        if (toEl && item.contains(toEl)) {
            return; // still inside the item or its bubble
        }
        closeSubmenu(item);
    });

    // ------------------------------------------------------------------ Focus
    // Same behavior for keyboard users (focusin/focusout bubble).
    document.addEventListener('focusin', function (e) {
        var item = closest(e.target, '.cd-menu-item[data-has-children="true"]');
        if (!item || item.classList.contains(OPEN)) {
            return;
        }
        var menu = item.closest('.cd-menu');
        if (!menu || !menu.classList.contains(ACTIVE)) {
            return;
        }
        openSubmenu(item);
    });

    document.addEventListener('focusout', function (e) {
        var item = closest(e.target, '.cd-menu-item[data-has-children="true"]');
        if (!item) {
            return;
        }
        var toEl = e.relatedTarget;
        if (toEl && item.contains(toEl)) {
            return;
        }
        closeSubmenu(item);
    });

    // ------------------------------------------------------------------ Init
    // Restore the persisted sidebar state on first load, and again after every
    // enhanced navigation (which otherwise resets the DOM to the expanded state).
    applyCollapsedState();
    if (window.Blazor && typeof window.Blazor.addEventListener === 'function') {
        window.Blazor.addEventListener('enhancedload', applyCollapsedState);
    }
})();
