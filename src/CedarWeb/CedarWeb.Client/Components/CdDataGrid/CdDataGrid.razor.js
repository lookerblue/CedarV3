// CdDataGrid 同目录 JS 模块。
// Collocated JS for CdDataGrid.
// 根据当前表头顺序测量列宽，并为冻结列计算 sticky left 偏移，
// Measures column widths and applies the sticky `left` offset to frozen cells
// 使冻结列在表格水平滚动时保持固定。同时标记最后一个冻结列，
// so they stay pinned while the grid scrolls horizontally. Also marks the last
// 供 CSS 在冻结区域末尾绘制分隔线。
// frozen column so CSS can draw a visual separator after the frozen region.

// 测量冻结列偏移、判断是否出现水平滚动，并更新表头和数据行的冻结标记。
// Measures frozen-column offsets, horizontal scroll state, and frozen markers for headers and body cells.
// 约定：冻结列必须连续排列在最左侧（选择列和 Frozen 列），由 CdDataGrid 保证。
// Assumption: frozen columns are contiguous at the left edge (selection column and Frozen columns), guaranteed by CdDataGrid.
export function measure(root) {
    if (!root || !root.querySelector) {
        return;
    }

    // 只有表格实际出现水平滚动时，才显示冻结区域右侧的分隔线。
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

    // 依次累加冻结列宽度，得到每个冻结列的 left 偏移。
    // Accumulate frozen-column widths to compute each frozen column's left offset.
    // 非冻结列不记录偏移，也不会参与固定区域。
    // Non-frozen columns receive no offset and are not part of the frozen region.
    for (var i = 0; i < headerCells.length; i++) {
        if (headerCells[i].classList.contains('cd-grid-cell--frozen')) {
            offsets[i] = offset;
            // 使用包含小数像素的实际宽度，避免 offsetWidth 取整造成相邻冻结列重叠或出现缝隙。
            // Use the actual fractional width so offsetWidth rounding does not make adjacent frozen columns overlap or leave gaps.
            offset += headerCells[i].getBoundingClientRect().width;
            lastFrozen = i;
        } else {
            offsets[i] = null;
        }
    }

    // 表头单元格：应用冻结列 left 偏移，并标记冻结区域最后一个表头。
    // Header cells.
    // Applies frozen-column left offsets and marks the last frozen header cell.
    for (var h = 0; h < headerCells.length; h++) {
        if (offsets[h] !== null) {
            headerCells[h].style.left = offsets[h] + 'px';
            headerCells[h].classList.toggle('cd-grid-cell--frozen-last', h === lastFrozen);
        }
    }

    // 数据行单元格：按表头相同列索引和偏移量处理冻结列。
    // Body cells.
    // Applies frozen-column offsets using the same column indexes as the header.
    // 同时为每行最后一个冻结列添加分隔标记。
    // Also mark the last frozen cell in each row for the divider.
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

// 绑定滚动样式和尺寸变化监听。
// Binds scroll styling and size-change observers.
// 滚动时临时显示较深滚动条，停止滚动约 600ms 后恢复；列宽或列顺序变化时重新测量。
// Shows a darker scrollbar while scrolling and restores it about 600ms after scrolling stops; re-measures when widths or column order change.
export function observe(root) {
    if (!root || root.__cdGridObserved) {
        return;
    }
    root.__cdGridObserved = true;

    // 水平或垂直滚动时临时显示滚动条，滚动停止后恢复较浅样式。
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

    // 使用 ResizeObserver 监听容器和表格尺寸变化，及时重新计算冻结列偏移。
    // Use ResizeObserver on the container and table to recalculate frozen-column offsets when sizes change.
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
