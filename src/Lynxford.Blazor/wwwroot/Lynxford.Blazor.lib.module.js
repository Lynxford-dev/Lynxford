import './lynx-nav.js';

// Blazor loads this file by its name and calls one of these functions, depending on which script the app uses.
export function afterWebStarted(blazor) { start(blazor); }
export function afterStarted(blazor) { start(blazor); }

let started = false;

function start(blazor) {
    if (started) return;
    started = true;
    blazor.registerCustomEventType('lynxdate', {
        createEventArgs: e => ({ value: e.target.value, half: half(e.target) }),
    });

    // A search box reports a pause in the typing as a change, so the server hears one word and not each letter.
    document.addEventListener('input', e => {
        // On a phone every letter is a composition: a longer pause, or a word would be cut in the middle.
        if (e.target.hasAttribute?.('data-lynx-live')) hold(e.target, 'change', e.isComposing ? 700 : 350);
    });
    // A date input reports a change after every digit of the year (0002, 0020, 0202): wait for the last one.
    document.addEventListener('change', e => {
        if (e.target.hasAttribute?.('data-lynx-date')) hold(e.target, 'lynxdate', 400);
    });
    document.addEventListener('input', e => { if (e.target.hasAttribute?.('data-lynx-mask')) mask(e); });
    document.addEventListener('keydown', e => { if (e.target.matches?.('[data-lynx-calendar] [data-day]')) walk(e); });
    new MutationObserver(leave).observe(document.body, { childList: true, subtree: true });
    // A place to drop files lights up while a file is held over it. The drop itself is the browser's: it lands on the input.
    let over;
    const mark = place => {
        if (place === over) return;
        over?.removeAttribute('data-over');
        place?.setAttribute('data-over', '');
        over = place;
    };
    document.addEventListener('dragover', e => mark(e.target.closest?.('[data-lynx-drop]')));
    for (const event of ['drop', 'dragend']) document.addEventListener(event, () => mark());
    // Where nothing is taken now, a file let go would be opened by the browser in place of the page.
    for (const event of ['dragover', 'drop']) document.addEventListener(event, e => {
        if (!e.target.closest?.('[data-lynx-drop]')?.querySelector('input:disabled')) return;
        e.preventDefault();
        e.dataTransfer.dropEffect = 'none';
    });
    // Out of the window.
    document.addEventListener('dragleave', e => { if (!e.relatedTarget && !e.clientX && !e.clientY) mark(); });
    // Firefox drags only what carries something.
    document.addEventListener('dragstart', e => { if (e.target.matches?.('[data-lynx-card]')) e.dataTransfer.setData('text/plain', ''); });
    // Safari does not focus a button that is clicked, and a closed dialog would not know where to give the focus back.
    document.addEventListener('click', e => {
        if (document.activeElement === document.body) e.target.closest?.('button')?.focus({ preventScroll: true });
    }, true);
    // Enter on a row, or on an event of a scheduler, is a click on it; the event is a button, so Space is too.
    document.addEventListener('keydown', e => {
        const space = e.key === ' ' && e.target.matches?.('[data-lynx-event]');
        if (space) e.preventDefault();
        if (space || e.key === 'Enter' && e.target.matches?.('tr[data-lynx-row], [data-lynx-event]')) e.target.click();
    });
    // Arrows move along the tabs and open them, Tab goes into the open one.
    document.addEventListener('keydown', e => {
        const step = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
        if (!step || !e.target.matches?.('[data-lynx-tab]')) return;
        const tabs = [...e.target.parentElement.querySelectorAll('[data-lynx-tab]:not(:disabled)')];
        const next = tabs[(tabs.indexOf(e.target) + step + tabs.length) % tabs.length];
        next.focus();
        next.click();
    });
    // The arrows walk along a chart: Tab comes to its last value.
    document.addEventListener('keydown', e => {
        const step = { ArrowRight: 'nextElementSibling', ArrowLeft: 'previousElementSibling' }[e.key];
        if (!step || !e.target.matches?.('[data-lynx-point]')) return;
        e.preventDefault();
        e.target[step]?.focus();
    });
    // The menu folds in the browser alone. The state is on <html>, where a drawing of the menu does not touch it.
    document.addEventListener('click', e => {
        if (!e.target.closest?.('[data-lynx-fold]')) return;
        const root = document.documentElement, folded = root.dataset.lynxNav !== 'folded';
        if (folded) root.dataset.lynxNav = 'folded'; else delete root.dataset.lynxNav;
        try { localStorage.setItem('lynx-nav', folded ? 'folded' : ''); } catch { /* Not remembered then. */ }
    });
    // Leaving the field or pressing Enter ends the wait, so a click on Save never overtakes the value.
    const finish = e => { release(e.target); reportHalf(e.target); reportMasked(e.target); };
    document.addEventListener('focusout', finish, true);
    document.addEventListener('keydown', e => { if (e.key === 'Enter') finish(e); }, true);
}

const waiting = new Map();

function hold(input, event, ms) {
    clearTimeout(waiting.get(input)?.timer);
    waiting.set(input, { event, timer: setTimeout(() => release(input, false), ms) });
}

// A date with only the day typed, or with the year 202: the browser shows it but has nothing to give.
const half = input => input.validity.badInput || input.value.startsWith('0') && input.type === 'date';

const halves = new WeakSet();

// The browser reports no change for a date that never became whole, so leaving the field says it.
function reportHalf(input) {
    if (!input.hasAttribute?.('data-lynx-date') || half(input) === halves.has(input)) return;
    if (half(input)) halves.add(input); else halves.delete(input);
    input.dispatchEvent(new Event('lynxdate', { bubbles: true }));
}

function release(input, leaving = true) {
    const held = waiting.get(input);
    if (!held || !leaving && half(input)) return;
    clearTimeout(held.timer);
    waiting.delete(input);
    input.dispatchEvent(new Event(held.event, { bubbles: true }));
}

// Puts the separators of a date while it is typed: 23 becomes 23., 4 becomes 04. (there is no 40th), "2." becomes 02.
// Only at the end of the text: a correction in the middle, a deletion or a paste is left as it is, the server reads it anyway.
function mask(e) {
    const input = e.target, pattern = input.dataset.lynxMask;
    if (!e.inputType?.startsWith('insertText') || input.selectionStart !== input.value.length) return;
    const separator = pattern.match(/[^dMy]/)[0], parts = pattern.split(separator);
    const most = { d: 3, M: 1 };
    const done = [];
    let now = '';
    for (const c of input.value) {
        const part = parts[done.length];
        if (!part) break;
        const digit = c >= '0' && c <= '9';
        if (!digit && !now) continue;
        if (digit) now += c;
        const last = done.length === parts.length - 1;
        if (now.length === part.length || !last && (!digit || now > (most[part[0]] ?? 9999))) {
            // Two digits of a year stay two: with zeros before them 26 would be the year 26.
            done.push(part[0] === 'y' ? now : now.padStart(part.length, '0'));
            now = '';
        }
    }
    const whole = done.length === parts.length;
    input.value = done.join(separator) + (whole || !done.length ? '' : separator) + now;
    // A whole date is reported at once, so that its error or the calendar does not wait for leaving the field.
    if (whole) masked.delete(input); else masked.add(input);
    if (whole) input.dispatchEvent(new Event('change', { bubbles: true }));
}

const masked = new WeakSet();

// Safari reports no change for a text that a script was the last to touch.
function reportMasked(input) {
    if (masked.delete(input)) input.dispatchEvent(new Event('change', { bubbles: true }));
}

let turning = false;

// The arrows in a calendar. The day may be in another month: turn the page, and wait until Blazor has drawn it.
function walk(e) {
    const days = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 }[e.key];
    const months = { PageUp: -1, PageDown: 1 }[e.key];
    if (!days && !months) return;
    e.preventDefault();
    if (turning) return;
    const calendar = e.target.closest('[data-lynx-calendar]');
    const day = new Date(e.target.dataset.day + 'T00:00Z');
    if (days) day.setUTCDate(day.getUTCDate() + days);
    else {
        const date = day.getUTCDate();
        day.setUTCDate(1);
        day.setUTCMonth(day.getUTCMonth() + months);
        day.setUTCDate(Math.min(date, new Date(Date.UTC(day.getUTCFullYear(), day.getUTCMonth() + 1, 0)).getUTCDate()));
    }
    const wanted = () => calendar.querySelector(`[data-day="${day.toISOString().slice(0, 10)}"]:not([data-other])`);
    if (wanted()) { wanted().focus(); return; }
    calendar.querySelector(`[data-step="${Math.sign(days ?? months)}"]`).click();
    turning = true;
    const until = Date.now() + 3000;
    (function wait() {
        if (!wanted() && calendar.isConnected && Date.now() < until) { requestAnimationFrame(wait); return; }
        wanted()?.focus();
        turning = false;
    })();
}

const leaving = '[data-lynx-leaves]';
const came = new WeakMap();

// Blazor takes a closed dialog, popup or message off the page at once. It is put back to fade away, deaf to clicks and keys.
function leave(changes) {
    for (const { addedNodes } of changes)
        for (const node of addedNodes) if (node.matches?.(leaving)) came.set(node, performance.now());
    for (const { target, removedNodes, nextSibling } of changes)
        for (const node of removedNodes) {
            // Still there: Blazor has only moved it.
            if (node.isConnected || !node.matches?.(leaving) || node.classList.contains('lynx-leaving') || !target.isConnected) continue;
            const speed = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--lynx-speed')) * 1000;
            // Gone before it was fully there: fading out from full strength would be a flash of the dark layer.
            if (!speed || performance.now() - came.get(node) < speed) continue;
            node.classList.add('lynx-leaving');
            node.inert = true;
            node.removeAttribute('id');
            target.insertBefore(node, nextSibling?.parentNode === target ? nextSibling : null);
            setTimeout(() => node.remove(), speed);
        }
}
