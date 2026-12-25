// A menu the user has folded stays folded. Linked in <head>, it is so from the first moment; without that it folds when Blazor starts.
try {
    if (localStorage.getItem('lynx-nav') === 'folded') document.documentElement.dataset.lynxNav = 'folded';
} catch { /* A browser that keeps nothing: the menu is open. */ }
