// Collocated JS for CdDataGrid.
// Measures column widths and applies the sticky `left` offset to frozen cells
// so they stay pinned while the grid scrolls horizontally. Also marks the last
// frozen column so CSS can draw a visual separator after the frozen region.

export function measure(root) {
    if (!root || !root.querySelector) {
        return;
    }

    // Show the frozen-region divider only when the grid can scroll horizontally.
    root.classList.toggle('cd-grid-hscroll', root.scrollWidth > root.clientWidth + 1);

    var table = root.querySelector('table.cd-grid-table');
    if (!table) {
        return;
    }

    var headerCells = table.querySelectorAll('thead th');
    var offsets = new Array(headerCells.length);
    var offset = 0;
    var lastFrozen = -1;

    for (var i = 0; i < headerCells.length; i++) {
        if (headerCells[i].classList.contains('cd-grid-cell--frozen')) {
            offsets[i] = offset;
            offset += headerCells[i].offsetWidth;
            lastFrozen = i;
        } else {
            offsets[i] = null;
        }
    }

    // Header cells.
    for (var h = 0; h < headerCells.length; h++) {
        if (offsets[h] !== null) {
            headerCells[h].style.left = offsets[h] + 'px';
            headerCells[h].classList.toggle('cd-grid-cell--frozen-last', h === lastFrozen);
        }
    }

    // Body cells.
    var rows = table.querySelectorAll('tbody tr');
    for (var r = 0; r < rows.length; r++) {
        var cells = rows[r].children;
        for (var c = 0; c < cells.length && c < offsets.length; c++) {
            if (cells[c].classList.contains('cd-grid-cell--frozen') && offsets[c] !== null) {
                cells[c].style.left = offsets[c] + 'px';
                cells[c].classList.toggle('cd-grid-cell--frozen-last', c === lastFrozen);
            }
        }
    }
}

export function observe(root) {
    if (!root || root.__cdGridObserved) {
        return;
    }
    root.__cdGridObserved = true;

    // Auto-hide scrollbars: show while scrolling, hide after a short idle.
    var hideTimer = null;
    root.addEventListener('scroll', function () {
        root.classList.add('cd-grid-scrolling');
        if (hideTimer) {
            clearTimeout(hideTimer);
        }
        hideTimer = setTimeout(function () {
            root.classList.remove('cd-grid-scrolling');
        }, 600);
    }, { passive: true });

    if (typeof ResizeObserver === 'undefined') {
        return;
    }

    var ro = new ResizeObserver(function () {
        measure(root);
    });
    ro.observe(root);

    var table = root.querySelector('table.cd-grid-table');
    if (table) {
        ro.observe(table);
    }
}
