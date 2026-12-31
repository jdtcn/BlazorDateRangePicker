/**
* @author: Sergey Zaikin zaikinsr@yandex.ru
* @copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* @license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

// Open pickers by container id. Everything a picker has registered is removed by removeListeners.
const pickers = new Map();
// Vertical margin of the popup in the styles
const gap = 7;

export function addClickOutsideEvent(elementId, parentId, dotnetHelper) {
    listen({ id: elementId, parentId, helper: dotnetHelper });
}

export function getPickerPosition(elementId, parentId, drops, opens) {
    const picker = pickers.get(elementId) ?? { id: elementId };
    Object.assign(picker, { parentId, drops, opens });
    if (!document.getElementById(parentId)) {
        console.warn(`DateRangePicker: there is no element with id "${parentId}". Set id="@context.Id" in the PickerTemplate.`);
    }
    place(picker);
}

export function removeListeners(elementId) {
    const picker = pickers.get(elementId);
    if (!picker) return;
    pickers.delete(elementId);
    picker.abort.abort();
    picker.resize.disconnect();
}

function listen(picker) {
    removeListeners(picker.id);
    const container = document.getElementById(picker.id);
    if (!container) return;

    picker.abort = new AbortController();
    // Moving the popup can change its width, which must not happen inside the observer callback
    picker.resize = new ResizeObserver(() => requestAnimationFrame(() => {
        if (pickers.get(picker.id) === picker) place(picker);
    }));
    pickers.set(picker.id, picker);

    const signal = picker.abort.signal;
    window.addEventListener('pointerdown', e => picker.pressedInside = isInside(picker, e), { signal, capture: true });
    window.addEventListener('click', e => onClick(picker, e), { signal });
    window.addEventListener('resize', () => place(picker), { signal, capture: true });
    window.addEventListener('scroll', () => place(picker), { signal, capture: true, passive: true });
    picker.resize.observe(container);
}

function isVisible(container) {
    return getComputedStyle(container.parentElement ?? container).visibility === 'visible';
}

function close(picker) {
    picker.helper.invokeMethodAsync('InvokeClickOutside').catch(error => {
        // The picker can be removed while the call is on its way
        if (document.getElementById(picker.id)) throw error;
    });
}

function onClick(picker, e) {
    const container = document.getElementById(picker.id);
    if (!container) return removeListeners(picker.id);
    if (!document.getElementById(picker.parentId) || !isVisible(container)) return;

    // A press inside that is released outside is a click on a common parent of both
    const inside = picker.pressedInside || isInside(picker, e);
    picker.pressedInside = false;
    if (!inside) close(picker);
}

// The path does not change when a Blazor handler has already removed the clicked element
function isInside(picker, e) {
    return e.composedPath().some(node => node.id === picker.id || node.id === picker.parentId);
}

function place(picker) {
    const container = document.getElementById(picker.id);
    if (!container) return removeListeners(picker.id);
    const anchor = document.getElementById(picker.parentId);
    if (!anchor || !picker.drops) return;

    // The width of a fixed element depends on the space left at its current position
    Object.assign(container.style, { position: 'fixed', left: '0px', right: 'auto' });
    const width = container.offsetWidth;
    const height = container.offsetHeight + gap;
    const rect = anchor.getBoundingClientRect();
    // Without the scrollbars, as fixed positions are counted
    const { clientWidth, clientHeight } = document.scrollingElement ?? document.documentElement;

    // The other side is used only if the popup fits there, otherwise the page can still be scrolled to it
    const fitsBelow = rect.bottom + height <= clientHeight;
    const fitsAbove = rect.top - height >= 0;
    const wantsUp = picker.drops === 'up';
    const flipped = wantsUp ? !fitsAbove && fitsBelow : !fitsBelow && fitsAbove;
    // Blazor does not know this attribute and keeps it
    container.toggleAttribute('data-flipped', flipped);

    let left = 'auto', right = 'auto';
    if (picker.opens === 'left') {
        if (rect.right - width < 0) left = '9px';
        else right = clientWidth - rect.right + 'px';
    } else {
        const x = picker.opens === 'center' ? rect.left + rect.width / 2 - width / 2 : rect.left;
        if (picker.opens === 'center' && x < 0) left = '9px';
        else if (x + width > clientWidth) right = '0px';
        else left = x + 'px';
    }
    const top = wantsUp !== flipped ? rect.top - container.offsetHeight : rect.bottom;
    Object.assign(container.style, { top: top + 'px', left, right });
}
