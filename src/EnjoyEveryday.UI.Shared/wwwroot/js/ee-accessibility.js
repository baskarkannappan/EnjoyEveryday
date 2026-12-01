/**
 * EnjoyEveryday Accessibility & Form Validation Bridge
 * Synchronizes programmatic ARIA state (aria-invalid, aria-describedby, live region)
 * with visual :user-invalid state (with WeakMap fallback for older browsers).
 */
(() => {
    if (window.__eeAccessibilityInitialized) return;
    window.__eeAccessibilityInitialized = true;

    const supportsUserInvalid = typeof CSS !== 'undefined' && CSS.supports && CSS.supports('selector(:user-invalid)');
    const dirtyState = new WeakMap();
    const flagged = new WeakSet();
    const announced = new WeakSet();

    const announcer = document.createElement('div');
    announcer.setAttribute('aria-live', 'polite');
    announcer.classList.add('visually-hidden');

    const attachAnnouncer = () => {
        if (document.body && !announcer.isConnected) {
            document.body.append(announcer);
        }
    };

    let announceTimer;
    let announcedField;

    const linkError = (el, shown) => {
        const errorId = el.dataset?.error;
        if (!errorId) return;
        const ids = (el.getAttribute('aria-describedby') || '')
            .split(/\s+/)
            .filter((id) => id && id !== errorId);
        if (shown) ids.push(errorId);
        if (ids.length) el.setAttribute('aria-describedby', ids.join(' '));
        else el.removeAttribute('aria-describedby');
    };

    const spokenText = (node) => {
        const copy = node.cloneNode(true);
        copy.querySelectorAll('[aria-hidden="true"]').forEach((n) => n.remove());
        copy.querySelectorAll('[role="img"][aria-label]').forEach((n) =>
            n.replaceWith(`${n.getAttribute('aria-label')}: `)
        );
        return (copy.textContent || '').replace(/\s+/g, ' ').trim();
    };

    const announceError = (el) => {
        const errorId = el.dataset?.error;
        if (!errorId) return;
        const error = document.getElementById(errorId);
        if (!error) return;
        attachAnnouncer();
        const label = el.labels?.[0] ? `${spokenText(el.labels[0])}: ` : '';
        clearTimeout(announceTimer);
        announcer.textContent = '';
        announcedField = el;
        announceTimer = setTimeout(() => {
            announcer.textContent = label + spokenText(error);
        }, 500);
    };

    const syncNativeAria = (el, announce = false) => {
        if (!el?.matches?.('input, select, textarea')) return;
        const invalid = el.matches(':user-invalid');
        if (invalid) {
            if (announce && !announced.has(el)) {
                announceError(el);
                announced.add(el);
            }
            el.setAttribute('aria-invalid', 'true');
            linkError(el, true);
            flagged.add(el);
        } else if (flagged.has(el) || el.getAttribute('aria-invalid') !== 'true') {
            el.setAttribute('aria-invalid', 'false');
            linkError(el, false);
            flagged.delete(el);
            announced.delete(el);
            if (announcedField === el) {
                clearTimeout(announceTimer);
                announcer.textContent = '';
            }
        }
    };

    const updateFallbackState = (el, announce = false) => {
        if (!el?.checkValidity) return;
        const isValid = el.validity.valid;
        el.classList.toggle('user-invalid-fallback', !isValid);
        el.classList.toggle('user-valid-fallback', isValid);
        if (!isValid) {
            if (announce && !announced.has(el)) {
                announceError(el);
                announced.add(el);
            }
            el.setAttribute('aria-invalid', 'true');
            linkError(el, true);
            flagged.add(el);
        } else if (flagged.has(el) || el.getAttribute('aria-invalid') !== 'true') {
            el.setAttribute('aria-invalid', 'false');
            linkError(el, false);
            flagged.delete(el);
            announced.delete(el);
        }
    };

    const initFields = (root) => {
        if (!root?.querySelectorAll) return;
        root.querySelectorAll('input, select, textarea').forEach((el) => {
            if (supportsUserInvalid) {
                syncNativeAria(el);
            } else if (!el.hasAttribute('aria-invalid')) {
                el.setAttribute('aria-invalid', 'false');
            }
        });
    };

    const init = () => {
        attachAnnouncer();
        initFields(document);

        if (supportsUserInvalid) {
            document.addEventListener('blur', (e) => syncNativeAria(e.target, true), true);
            document.addEventListener('input', (e) => {
                if (e.target?.hasAttribute?.('aria-invalid')) syncNativeAria(e.target);
            });
            document.addEventListener('change', (e) => syncNativeAria(e.target, true), true);
            document.addEventListener('invalid', (e) => {
                announced.add(e.target);
                syncNativeAria(e.target);
            }, true);
            document.addEventListener('reset', (e) => {
                setTimeout(() => {
                    const els = e.target?.elements ? [...e.target.elements] : [];
                    els.forEach((el) => syncNativeAria(el));
                });
            }, true);
        } else {
            const handleFallbackEvent = (event) => {
                const input = event.target;
                if (event.type === 'reset') {
                    const controls = input?.elements || [];
                    for (const control of controls) {
                        dirtyState.delete(control);
                        control.classList.remove('user-invalid-fallback', 'user-valid-fallback');
                        if (control.matches?.('input, select, textarea')) {
                            control.setAttribute('aria-invalid', 'false');
                        }
                        if (control.dataset?.error) linkError(control, false);
                    }
                    return;
                }
                if (!input?.checkValidity) return;
                if (event.type === 'invalid') {
                    dirtyState.set(input, { hasInteracted: true, hasBlurred: true });
                    updateFallbackState(input, false);
                    return;
                }
                if (event.type === 'input' || event.type === 'change') {
                    const state = dirtyState.get(input) || { hasInteracted: false, hasBlurred: false };
                    state.hasInteracted = true;
                    dirtyState.set(input, state);
                    if (state.hasBlurred) updateFallbackState(input, event.type === 'change');
                } else if (event.type === 'blur') {
                    const state = dirtyState.get(input) || { hasInteracted: false, hasBlurred: false };
                    state.hasBlurred = true;
                    dirtyState.set(input, state);
                    if (state.hasInteracted) updateFallbackState(input, true);
                }
            };

            document.addEventListener('blur', handleFallbackEvent, true);
            document.addEventListener('input', handleFallbackEvent);
            document.addEventListener('change', handleFallbackEvent, true);
            document.addEventListener('invalid', handleFallbackEvent, true);
            document.addEventListener('reset', handleFallbackEvent, true);
        }

        if (document.body && typeof MutationObserver !== 'undefined') {
            const observer = new MutationObserver((mutations) => {
                for (const m of mutations) {
                    for (const node of m.addedNodes) {
                        if (node.nodeType !== 1) continue;
                        if (node.matches?.('input, select, textarea')) {
                            if (supportsUserInvalid) syncNativeAria(node);
                            else if (!node.hasAttribute('aria-invalid')) node.setAttribute('aria-invalid', 'false');
                        } else {
                            initFields(node);
                        }
                    }
                }
            });
            observer.observe(document.body, { childList: true, subtree: true });
        }
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init, { once: true });
    } else {
        init();
    }
})();
