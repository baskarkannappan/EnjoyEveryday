// EnjoyEveryday Theme Manager (persists user choice in localStorage)
(function () {
    const STORAGE_KEY = 'ee-theme';
    const VALID_THEMES = ['scandinavian', 'slate-teal', 'terracotta', 'fjord'];

    function normalize(theme) {
        return VALID_THEMES.includes(theme) ? theme : 'scandinavian';
    }

    function apply(theme) {
        const resolved = normalize(theme);
        if (resolved === 'scandinavian') {
            document.documentElement.removeAttribute('data-theme');
        } else {
            document.documentElement.setAttribute('data-theme', resolved);
        }
        return resolved;
    }

    window.eeTheme = {
        get: function () {
            try {
                return normalize(localStorage.getItem(STORAGE_KEY));
            } catch {
                return 'scandinavian';
            }
        },
        set: function (theme) {
            const resolved = apply(theme);
            try {
                localStorage.setItem(STORAGE_KEY, resolved);
            } catch {
                // Ignore storage quota / private mode errors
            }
            window.dispatchEvent(new CustomEvent('ee-theme-changed', { detail: { theme: resolved } }));
            return resolved;
        },
        toggle: function () {
            const next = this.get() === 'slate-teal' ? 'scandinavian' : 'slate-teal';
            return this.set(next);
        }
    };

    // Sync across browser tabs
    window.addEventListener('storage', function (e) {
        if (e.key === STORAGE_KEY) {
            apply(e.newValue);
        }
    });
})();
