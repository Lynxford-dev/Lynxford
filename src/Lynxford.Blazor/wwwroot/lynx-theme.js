// Shows another theme as a circle that grows from the click. A browser without view transitions (before Chrome 111, Firefox 144,
// Safari 18) passes from colour to colour instead: see the transition of :root in lynx.css.
let clicked = null;
addEventListener('pointerdown', e => { clicked = { x: e.clientX, y: e.clientY }; }, true);
addEventListener('keydown', () => { clicked = null; }, true);

export function change(style, css) {
    // Blazor's own text node, so that Blazor finds it where it left it.
    const paint = () => { style.firstChild.data = css; };
    if (!document.startViewTransition || matchMedia('(prefers-reduced-motion: reduce)').matches) {
        paint();
        return;
    }
    const root = document.documentElement, { x, y } = clicked ?? middle(document.activeElement);
    const radius = Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y));
    root.classList.add('lynx-reveal');
    const transition = document.startViewTransition(paint);
    transition.ready.then(
        () => root.animate(
            { clipPath: [`circle(0 at ${x}px ${y}px)`, `circle(${radius}px at ${x}px ${y}px)`] },
            { duration: 450, easing: 'ease-in-out', pseudoElement: '::view-transition-new(root)' }),
        () => { /* The tab is in the background: the theme is there, only without the show. */ });
    transition.finished.finally(() => root.classList.remove('lynx-reveal'));
}

function middle(element) {
    const box = element.getBoundingClientRect();
    return { x: box.left + box.width / 2, y: box.top + Math.min(box.height, innerHeight) / 2 };
}
