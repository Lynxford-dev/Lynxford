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
        if (e.target.hasAttribute?.('data-lynx-live') && !e.isComposing) hold(e.target, 'change', 350);
    });
    // A date input reports a change after every digit of the year (0002, 0020, 0202): wait for the last one.
    document.addEventListener('change', e => {
        if (e.target.hasAttribute?.('data-lynx-date')) hold(e.target, 'lynxdate', 400);
    });
    // A place to drop files lights up while a file is held over it. The drop itself is the browser's: it lands on the input.
    for (const event of ['dragenter', 'dragleave', 'drop'])
        document.addEventListener(event, e => e.target.closest?.('[data-lynx-drop]')?.toggleAttribute('data-over', event === 'dragenter'));
    // Firefox drags only what carries something.
    document.addEventListener('dragstart', e => { if (e.target.matches?.('[data-lynx-card]')) e.dataTransfer.setData('text/plain', ''); });
    // Enter on a row is a click on it.
    document.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.matches?.('tr[data-lynx-row]')) e.target.click(); });
    // Arrows move along the tabs and open them, Tab goes into the open one.
    document.addEventListener('keydown', e => {
        const step = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
        if (!step || !e.target.matches?.('.lynx-tab')) return;
        const tabs = [...e.target.parentElement.querySelectorAll('.lynx-tab:not(:disabled)')];
        const next = tabs[(tabs.indexOf(e.target) + step + tabs.length) % tabs.length];
        next.focus();
        next.click();
    });
    // Leaving the field or pressing Enter ends the wait, so a click on Save never overtakes the value.
    const finish = e => { release(e.target); reportHalf(e.target); };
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
