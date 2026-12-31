/**
* @author: Sergey Zaikin zaikinsr@yandex.ru
* @copyright: Copyright (c) 2019 Sergey Zaikin. All rights reserved.
* @license: Licensed under the MIT license. See http://www.opensource.org/licenses/mit-license.php
*/

// The open pickers. The key is the id of the container. removeListeners removes all listeners and observers of a picker.
const pickers = new Map();
// The vertical margin of the popup in the CSS file.
const gap = 7;

export function addClickOutsideEvent(elementId, parentId, dotnetHelper) {
    listen({ id: elementId, parentId, helper: dotnetHelper });
}

export function getPickerPosition(elementId, parentId, drops, opens) {
    const picker = pickers.get(elementId) ?? { id: elementId };
    Object.assign(picker, { parentId, drops, opens });
    if (!document.getElementById(parentId)) {
        console.warn(`DateRangePicker: There is no element with the id "${parentId}". Set id="@context.Id" on the root element in PickerTemplate.`);
    }
    place(picker);
}

// An inline picker has no anchor and no position. It uses the script only for the keyboard.
export function addKeyboard(elementId) {
    listen({ id: elementId });
}

export function removeListeners(elementId) {
    const picker = pickers.get(elementId);
    if (!picker) return;
    pickers.delete(elementId);
    picker.abort.abort();
    picker.resize.disconnect();
    stopWaiting(picker);

    // If the user closed the popup with the keyboard, move the focus back to the anchor.
    const container = document.getElementById(elementId);
    const focused = document.activeElement;
    if (picker.keyboard && (focused === document.body || container?.contains(focused))) {
        focusWithoutEvents(document.getElementById(picker.parentId));
    }
}

function listen(picker) {
    removeListeners(picker.id);
    const container = document.getElementById(picker.id);
    if (!container) return;

    picker.abort = new AbortController();
    // A new position can change the width of the popup. This must not occur in the callback of the observer.
    picker.resize = new ResizeObserver(() => requestAnimationFrame(() => {
        if (pickers.get(picker.id) === picker) place(picker);
    }));
    pickers.set(picker.id, picker);

    const signal = picker.abort.signal;
    if (picker.helper) {
        window.addEventListener('pointerdown', e => picker.pressedInside = isInside(picker, e), { signal, capture: true });
        window.addEventListener('click', e => onClick(picker, e), { signal });
        window.addEventListener('resize', () => place(picker), { signal, capture: true });
        window.addEventListener('scroll', () => place(picker), { signal, capture: true, passive: true });
        picker.resize.observe(container);
    }

    for (const element of [container, document.getElementById(picker.parentId)]) {
        element?.addEventListener('keydown', e => onKeyDown(picker, element, e), { signal });
        element?.addEventListener('focusout', e => onFocusOut(picker, e), { signal });
    }
    container.addEventListener('pointerdown', () => picker.keyboard = false, { signal });
    container.addEventListener('focusin', onFocusIn, { signal });
}

function isVisible(container) {
    return getComputedStyle(container.parentElement ?? container).visibility === 'visible';
}

function close(picker) {
    picker.helper?.invokeMethodAsync('InvokeClickOutside').catch(error => {
        // Ignore the error if Blazor removed the picker during the call.
        if (document.getElementById(picker.id)) throw error;
    });
}

function onClick(picker, e) {
    const container = document.getElementById(picker.id);
    if (!container) return removeListeners(picker.id);
    if (!document.getElementById(picker.parentId) || !isVisible(container)) return;

    // The user can press the button inside the popup and release it outside. Then the target of the click is a common parent.
    const inside = picker.pressedInside || isInside(picker, e);
    picker.pressedInside = false;
    if (!inside) close(picker);
}

// Use the path of the event. It stays the same if a Blazor handler already removed the clicked element.
function isInside(picker, e) {
    return e.composedPath().some(node => node.id === picker.id || node.id === picker.parentId);
}

function place(picker) {
    const container = document.getElementById(picker.id);
    if (!container) return removeListeners(picker.id);
    const anchor = document.getElementById(picker.parentId);
    if (!anchor || !picker.drops) return;

    // The width of a fixed element depends on the space at its current position. Thus, move it to the left side first.
    Object.assign(container.style, { position: 'fixed', left: '0px', right: 'auto' });
    const width = container.offsetWidth;
    const height = container.offsetHeight + gap;
    const rect = anchor.getBoundingClientRect();
    // These sizes do not include the scrollbars. Fixed positions do not include them either.
    const { clientWidth, clientHeight } = document.scrollingElement ?? document.documentElement;

    // Use the other side only if there is sufficient space. If not, the user can scroll the page to the popup.
    const fitsBelow = rect.bottom + height <= clientHeight;
    const fitsAbove = rect.top - height >= 0;
    const wantsUp = picker.drops === 'up';
    const flipped = wantsUp ? !fitsAbove && fitsBelow : !fitsBelow && fitsAbove;
    // Blazor does not render this attribute. Thus, Blazor does not remove it.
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

// Each calendar has one tab stop. It is the day that had the focus last.
function onFocusIn(e) {
    if (!e.target.matches('[data-date]')) return;
    for (const day of e.target.closest('[data-month]').querySelectorAll('[data-date][tabindex="0"]')) day.tabIndex = -1;
    e.target.tabIndex = 0;
}

// Close the popup only after the Tab key. A click on a button also moves the focus.
// If the button calls Toggle(), it must find the popup open.
function onFocusOut(picker, e) {
    const tabbed = picker.tab;
    picker.tab = false;
    if (!tabbed || !e.relatedTarget) return;
    const container = document.getElementById(picker.id);
    const anchor = document.getElementById(picker.parentId);
    if (container && isVisible(container) && !container.contains(e.relatedTarget) && !anchor?.contains(e.relatedTarget)) close(picker);
}

function onKeyDown(picker, element, e) {
    const container = document.getElementById(picker.id);
    if (e.defaultPrevented || !container || !isVisible(container)) return;
    const inPopup = element === container;
    if (inPopup) picker.keyboard = true;
    picker.tab = e.key === 'Tab';
    if (e.ctrlKey || e.altKey || e.metaKey) return;

    let handled = true;
    if (e.key === 'Escape' && picker.helper) {
        close(picker);
    } else if (!inPopup) {
        handled = e.key === 'ArrowDown' && !e.target.matches('select, textarea') && focusPopup(container);
    } else if ((e.key === 'Enter' || e.key === ' ') && e.target.matches('[data-date], .ranges li, .calendar-table th[role=button]')) {
        if (!e.repeat) e.target.click();
    } else if (e.target.matches('[data-date]')) {
        handled = onDayKey(picker, container, e.target, e.key);
    } else {
        handled = false;
    }

    if (handled) {
        e.preventDefault();
        // If the picker is in a dialog, the dialog must not close together with the popup.
        e.stopPropagation();
    }
}

// Moves the focus to the selected day. If the calendars are hidden, moves the focus to the first range.
function focusPopup(container) {
    const target = [...container.querySelectorAll('[data-date][tabindex="0"]'), ...container.querySelectorAll('.ranges li')]
        .find(element => element.getClientRects().length);
    target?.focus();
    return !!target;
}

function onDayKey(picker, container, day, key) {
    const date = new Date(day.dataset.date + 'T00:00:00Z');
    const week = [...day.parentElement.querySelectorAll('[data-date]')];
    const forward = getComputedStyle(day).direction === 'rtl' ? -1 : 1;
    const days = {
        ArrowLeft: -forward, ArrowRight: forward, ArrowUp: -7, ArrowDown: 7,
        Home: -week.indexOf(day), End: week.length - 1 - week.indexOf(day)
    }[key];
    const months = { PageUp: -1, PageDown: 1 }[key];
    if (days === undefined && !months) return false;
    // The calendar did not show the other month yet. Ignore the key.
    if (picker.wait?.day === day) return true;

    if (months) {
        // Go to the same day of the other month. If this day does not exist, go to the last day.
        const number = date.getUTCDate();
        date.setUTCMonth(date.getUTCMonth() + months + 1, 0);
        date.setUTCDate(Math.min(number, date.getUTCDate()));
    } else {
        date.setUTCDate(date.getUTCDate() + days);
    }
    const target = date.toISOString().slice(0, 10);
    if (target === day.dataset.date) return true;

    const grid = day.closest('[data-month]');
    const focusTarget = () => {
        const found = [grid, ...container.querySelectorAll('[data-month]')]
            .find(x => x.dataset.month === target.slice(0, 7))?.querySelector(`[data-date="${target}"]`);
        if (found) {
            stopWaiting(picker);
            if (document.activeElement === day) found.focus();
        }
        return !!found;
    };
    if (focusTarget()) return true;

    // On Blazor Server, the new month appears after a call to the server. Wait for it.
    const button = grid.closest('table').querySelector(target < day.dataset.date ? 'th.prev.available' : 'th.next.available');
    if (!button) return true;
    stopWaiting(picker);
    const observer = new MutationObserver(focusTarget);
    observer.observe(container, { subtree: true, attributeFilter: ['data-date', 'data-month'] });
    picker.wait = { day, observer, timer: setTimeout(() => stopWaiting(picker), 5000) };
    button.click();
    return true;
}

function stopWaiting(picker) {
    picker.wait?.observer.disconnect();
    clearTimeout(picker.wait?.timer);
    picker.wait = null;
}

// Moves the focus and hides the focus events from Blazor. If Blazor gets these events, the input opens the popup again.
function focusWithoutEvents(element) {
    const stop = e => e.stopImmediatePropagation();
    window.addEventListener('focus', stop, true);
    window.addEventListener('focusin', stop, true);
    element?.focus();
    window.removeEventListener('focus', stop, true);
    window.removeEventListener('focusin', stop, true);
}
