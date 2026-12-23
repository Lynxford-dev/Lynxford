// The field to go to: the first one from the top the user can see; if all are hidden, the first of those.
export function first(ids) {
    const fields = ids.map(id => document.getElementById(id)).filter(Boolean)
        .sort((a, b) => a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1);
    return (fields.find(f => f.getClientRects().length > 0) ?? fields[0])?.id ?? null;
}

export function show(id) {
    const field = document.getElementById(id);
    if (!field) return;
    const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
    field.focus({ preventScroll: true });
    field.scrollIntoView({ block: 'center', behavior: calm ? 'auto' : 'smooth' });
}
