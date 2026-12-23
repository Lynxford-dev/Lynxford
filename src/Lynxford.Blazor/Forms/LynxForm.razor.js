// The field to go to: the first one from the top the user can see; if all are hidden, the first of those.
export function first(ids) {
    const fields = ids.map(id => document.getElementById(id)).filter(Boolean)
        .sort((a, b) => a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1);
    return (fields.find(f => f.getClientRects().length > 0) ?? fields[0])?.id ?? null;
}

export function show(id) {
    const field = document.getElementById(id);
    if (!field) return;
    // Several inputs in one field: the focus goes to the chosen one, or to the first.
    const input = field.matches('fieldset') ? field.querySelector('input:checked, input') ?? field : field;
    const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
    input.focus({ preventScroll: true });
    field.scrollIntoView({ block: 'center', behavior: calm ? 'auto' : 'smooth' });
}
