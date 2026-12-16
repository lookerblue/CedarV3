// Collocated JS for CdPopConfirm: fixed positioning with automatic vertical
// flip, plus outside-click and Escape handling.

function position(trigger, bubble, preferred) {
    const triggerRect = trigger.getBoundingClientRect();
    const gap = 8;
    const margin = 8;

    // Switch to fixed positioning before measuring so the bubble is sized
    // against the viewport rather than the inline trigger wrapper.
    if (bubble.style.position !== 'fixed') {
        bubble.style.position = 'fixed';
        bubble.style.top = '0px';
        bubble.style.left = '0px';
    }

    const bubbleRect = bubble.getBoundingClientRect();

    let placement = preferred === 'top' ? 'top' : 'bottom';
    const spaceBelow = window.innerHeight - triggerRect.bottom;
    const spaceAbove = triggerRect.top;

    if (placement === 'bottom' && spaceBelow < bubbleRect.height + gap && spaceAbove > bubbleRect.height + gap) {
        placement = 'top';
    } else if (placement === 'top' && spaceAbove < bubbleRect.height + gap && spaceBelow > bubbleRect.height + gap) {
        placement = 'bottom';
    }

    let top = placement === 'bottom'
        ? triggerRect.bottom + gap
        : triggerRect.top - bubbleRect.height - gap;

    let left = triggerRect.left;
    if (left + bubbleRect.width > window.innerWidth - margin) {
        left = window.innerWidth - bubbleRect.width - margin;
    }
    if (left < margin) {
        left = margin;
    }

    bubble.style.position = 'fixed';
    bubble.style.top = `${Math.round(top)}px`;
    bubble.style.left = `${Math.round(left)}px`;
    bubble.dataset.placement = placement;

    const triggerCenter = triggerRect.left + triggerRect.width / 2;
    const arrowLeft = Math.min(Math.max(triggerCenter - left, 16), Math.max(bubbleRect.width - 16, 16));
    bubble.style.setProperty('--cd-popconfirm-arrow-left', `${Math.round(arrowLeft)}px`);
}

export function attach(trigger, bubble, preferred, dotNetRef) {
    if (!trigger || !bubble) {
        return;
    }

    const update = () => position(trigger, bubble, preferred);
    update();

    const onDocumentClick = (event) => {
        const target = event.target;
        if (trigger.contains(target) || bubble.contains(target)) {
            return;
        }
        dotNetRef.invokeMethodAsync('CloseFromJs');
    };

    const onKeyDown = (event) => {
        if (event.key === 'Escape') {
            dotNetRef.invokeMethodAsync('CloseFromJs');
        }
    };

    document.addEventListener('click', onDocumentClick);
    document.addEventListener('keydown', onKeyDown);
    window.addEventListener('resize', update);
    document.addEventListener('scroll', update, true);

    trigger.__cdPopConfirmCleanup = () => {
        document.removeEventListener('click', onDocumentClick);
        document.removeEventListener('keydown', onKeyDown);
        window.removeEventListener('resize', update);
        document.removeEventListener('scroll', update, true);
        delete trigger.__cdPopConfirmCleanup;
    };
}

export function detach(trigger) {
    if (trigger && trigger.__cdPopConfirmCleanup) {
        trigger.__cdPopConfirmCleanup();
    }
}
