// ============================================================================
// Cedar layout framework - menu interaction
// State is reflected through CSS classes on the DOM (cd-*).
// Event delegation on `document` keeps this working across Blazor's
// enhanced navigation, which re-renders the layout markup without a full load.
// ============================================================================
(function () {
    'use strict';

    var ACTIVE = 'cd-active';
    var COLLAPSED = 'cd-sidebar-collapsed';

    function closest(el, selector) {
        if (!el || typeof el.closest !== 'function') {
            return null;
        }
        return el.closest(selector);
    }

    function findPage(el) {
        return closest(el, '.cd-page') || document.querySelector('.cd-page');
    }

    function deactivateMenus() {
        var menus = document.querySelectorAll('.cd-menu');
        for (var i = 0; i < menus.length; i++) {
            menus[i].classList.remove(ACTIVE);
        }
    }

    document.addEventListener('click', function (e) {
        var target = e.target;
        if (!target || typeof target.closest !== 'function') {
            return;
        }

        // Collapse button inside the sidebar top.
        var sidebarToggle = closest(target, '.cd-sidebar-toggle');
        if (sidebarToggle) {
            var page = findPage(sidebarToggle);
            if (page) {
                page.classList.add(COLLAPSED);
            }
            deactivateMenus();
            return;
        }

        // Expand button inside the main top (visible only when collapsed).
        var mainToggle = closest(target, '.cd-main-toggle');
        if (mainToggle) {
            var pageToExpand = findPage(mainToggle);
            if (pageToExpand) {
                pageToExpand.classList.remove(COLLAPSED);
            }
            return;
        }

        var menu = closest(target, '.cd-menu');
        if (menu) {
            var link = closest(target, '.cd-menu-link');
            var subLink = closest(target, '.cd-menu-sub-link');
            var item = closest(target, '.cd-menu-item');

            // First-level item that owns a submenu: activate the menu and let
            // CSS (:hover) expand the submenu. It never triggers navigation.
            if (link && item && item.getAttribute('data-has-children') === 'true') {
                menu.classList.add(ACTIVE);
                return;
            }

            // Leaf first-level item or second-level item: navigation proceeds,
            // so deactivate the menu afterwards.
            if ((link && item) || subLink) {
                deactivateMenus();
            }

            // Any other click inside the menu container (e.g. its padding)
            // leaves the current state untouched.
            return;
        }

        // Click outside the menu container: deactivate the menu.
        deactivateMenus();
    });
})();
