(() => {
    const modalId = 'components-reconnect-modal';
    let reconnecting = false;

    async function tryRecoverCircuit() {
        if (reconnecting || document.visibilityState !== 'visible') return;

        const modal = document.getElementById(modalId);
        if (!modal) return;

        const cl = modal.classList;
        if (cl.contains('components-reconnect-rejected')) {
            location.reload();
            return;
        }

        const needsRecover =
            cl.contains('components-reconnect-failed') ||
            cl.contains('components-reconnect-paused') ||
            cl.contains('components-reconnect-show');

        if (!needsRecover || !window.Blazor) return;

        reconnecting = true;
        try {
            if (typeof window.Blazor.reconnect === 'function') {
                const ok = await window.Blazor.reconnect();
                if (ok) return;
            }
            if (typeof window.Blazor.resumeCircuit === 'function') {
                const resumed = await window.Blazor.resumeCircuit();
                if (resumed) return;
            }
            location.reload();
        } catch {
            // Stay on modal; next visibility/online event or manual Retry will try again.
        } finally {
            reconnecting = false;
        }
    }

    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible') {
            setTimeout(tryRecoverCircuit, 250);
        }
    });

    window.addEventListener('online', () => {
        setTimeout(tryRecoverCircuit, 250);
    });
})();
