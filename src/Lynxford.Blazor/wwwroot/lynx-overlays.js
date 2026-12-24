// The browser's half of dialogs and popups. Each function returns an object whose close() undoes everything it did.
const focusable = 'a[href], button:not(:disabled), input:not(:disabled):not([type=hidden]), select:not(:disabled), textarea:not(:disabled), [tabindex="0"]';
const seen = e => e.getClientRects().length > 0;
// tabindex -1: a day of the calendar, reached with the arrows and not with Tab.
const inside = box => [...box.querySelectorAll(focusable)].filter(e => seen(e) && e.tabIndex >= 0);

// A second Escape may come after the server has closed it and let go of it: there is nobody to hear it, and nothing is wrong.
const ask = owner => owner.invokeMethodAsync('Close').catch(() => { });

const dialogs = [];
const popups = [];

export function openDialog(owner, layer) {
    // A popup it was opened from would lie over it and take its keys: it closes, and the focus comes back to its button later.
    const from = popups.find(p => p.popup.contains(document.activeElement));
    const before = from ? target(from.anchor) : document.activeElement;
    for (const popup of [...popups]) popup.close();
    const box = layer.querySelector('[role=dialog]') ?? layer;
    let typed = false;
    let pressed = null;

    const close = () => ask(owner);
    const onKey = e => {
        // Escape that ends the choice of a word (Chinese, Japanese) is not for the dialog.
        if (dialogs.at(-1) !== layer || e.isComposing) return;
        if (e.key === 'Escape') close();
        if (e.key === 'Tab') keepInside(box, e);
    };
    // Text selected with the mouse and released outside is not a click beside the dialog.
    const onPress = e => { pressed = e.target; };
    const onClick = e => {
        if (e.target !== layer || pressed !== layer) return;
        // A stray click must not throw away what was typed; Escape and ✕ are deliberate.
        if (typed) box.animate({ transform: ['none', 'scale(1.015)', 'none'] }, 160);
        else close();
    };
    const onInput = () => { typed = true; };

    dialogs.push(layer);
    // Only a page that has a scroll bar keeps the place for it, so the page never jumps sideways.
    const page = document.documentElement;
    if (page.scrollHeight > page.clientHeight) page.classList.add('lynx-still');
    document.addEventListener('keydown', onKey);
    layer.addEventListener('pointerdown', onPress);
    layer.addEventListener('click', onClick);
    layer.addEventListener('input', onInput);
    (box.querySelector('[autofocus]') ?? inside(box).find(e => e.matches('input, select, textarea')) ?? box).focus();

    return {
        close() {
            dialogs.splice(dialogs.indexOf(layer), 1);
            if (dialogs.length === 0) document.documentElement.classList.remove('lynx-still');
            document.removeEventListener('keydown', onKey);
            if (loses(layer)) before?.focus?.();
        },
    };
}

export function openPopup(owner, popup, anchorId, kind) {
    const anchor = document.getElementById(anchorId);
    if (!anchor) throw new Error(`There is no element with the id "${anchorId}" to open a popup at.`);
    const close = () => ask(owner);
    const items = () => [...popup.querySelectorAll('[data-lynx-item]:not(:disabled)')];
    // In a list the focus stays in the input, so the option the arrows stand on is marked here and never sent to the server.
    let marked = null;

    // A calendar opened from a field in this popup lies beside it in the page, and still belongs to it.
    const holds = node => popup.contains(node) || popups.some(p => p !== me && popup.contains(p.anchor) && p.holds(node));
    const beside = node => !holds(node) && !anchor.contains(node);
    const me = { popup, anchor, holds, beside, close };

    const mark = item => {
        marked?.removeAttribute('data-marked');
        marked = item;
        marked?.setAttribute('data-marked', '');
        marked?.scrollIntoView({ block: 'nearest' });
        if (marked) anchor.setAttribute('aria-activedescendant', marked.id);
        else anchor.removeAttribute('aria-activedescendant');
    };

    const move = step => {
        const all = items();
        if (all.length === 0) return;
        const now = all.indexOf(kind === 'List' ? marked : document.activeElement);
        const next = all[now < 0 && step < 0 ? all.length - 1 : (now + step + all.length) % all.length];
        if (kind === 'List') mark(next); else next.focus();
    };

    const onKey = e => {
        if (popups.at(-1) !== me || e.isComposing) return;
        if (e.key === 'Escape') close();
        // No items: the arrows are for what is inside, the days of a calendar.
        else if (e.key.startsWith('Arrow') && items().length === 0) return;
        else if (e.key === 'ArrowDown') move(1);
        else if (e.key === 'ArrowUp') move(-1);
        else if (e.key === 'Enter' && kind === 'List' && marked?.isConnected) marked.click();
        else if (e.key === 'Tab') {
            if (kind === 'Panel') keepInside(popup, e);
            else { close(); return; }
        }
        else return;
        // The dialog under the popup must not hear the same key.
        e.stopImmediatePropagation();
        if (e.key !== 'Tab') e.preventDefault();
    };
    // One that stands in another popup goes away together with it.
    const onPress = e => {
        if (beside(e.target) && !popups.some(p => p.popup.contains(anchor) && p.beside(e.target))) close();
    };
    // A day or an option chosen with the mouse is as good as typed: the dialog under it must not close by a stray click.
    const onChoice = () => { if (kind !== 'Menu') dialogOf(anchor)?.dispatchEvent(new Event('input')); };

    const place = () => {
        if (!popup.isConnected) return;
        const gap = 4, edge = 8;
        const at = anchor.getBoundingClientRect();
        const below = innerHeight - at.bottom - gap - edge, above = at.top - gap - edge;
        const up = below < Math.min(popup.scrollHeight, 200) && above > below;
        popup.style.maxHeight = `min(26rem, ${up ? above : below}px)`;
        if (kind !== 'Panel') popup.style.minWidth = `${at.width}px`;
        const width = popup.offsetWidth, height = popup.offsetHeight;
        const left = at.left + width > innerWidth - edge ? at.right - width : at.left;
        popup.style.left = `${Math.max(edge, left)}px`;
        popup.style.top = `${up ? at.top - gap - height : at.bottom + gap}px`;
        popup.style.visibility = 'visible';
        if (!popup.dataset.open) popup.dataset.open = up ? 'up' : 'down';
    };

    // What was found changes the popup's size; the page may scroll under it.
    popups.push(me);
    const sized = new ResizeObserver(place);
    sized.observe(popup);
    addEventListener('scroll', place, true);
    addEventListener('resize', place);
    document.addEventListener('keydown', onKey, true);
    document.addEventListener('pointerdown', onPress, true);
    popup.addEventListener('click', onChoice);
    place();
    if (kind !== 'List') (popup.querySelector('[autofocus]') ?? inside(popup)[0] ?? popup).focus({ preventScroll: true });

    return {
        close() {
            popups.splice(popups.indexOf(me), 1);
            sized.disconnect();
            removeEventListener('scroll', place, true);
            removeEventListener('resize', place);
            document.removeEventListener('keydown', onKey, true);
            document.removeEventListener('pointerdown', onPress, true);
            anchor.removeAttribute('aria-activedescendant');
            if (loses(popup)) target(anchor)?.focus({ preventScroll: true });
        },
    };
}

// The anchor of a date is the box around its input: the focus goes to the button, or a phone would show its keyboard.
const target = anchor => anchor.matches(focusable) ? anchor : inside(anchor).at(-1);

// The dialog an element stands in, also when it stands in a popup opened from there.
function dialogOf(element) {
    const under = popups.find(p => p.popup.contains(element));
    return under ? dialogOf(under.anchor) : element.closest('[data-lynx-dialog]');
}

// The focus is about to leave the page together with this dialog or popup, or has just left. Not when it already stands
// elsewhere: the user has clicked another field.
const loses = box => box.contains(document.activeElement) || document.activeElement === document.body || document.activeElement === null;

function keepInside(box, e) {
    const all = inside(box);
    const edge = e.shiftKey ? all[0] : all.at(-1);
    if (box.contains(document.activeElement) && document.activeElement !== edge && document.activeElement !== box) return;
    e.preventDefault();
    (e.shiftKey ? all.at(-1) : all[0])?.focus();
}
