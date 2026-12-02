// SollyUI boot script. Include it in <head> as a classic (non-module) script,
// before the stylesheet, to apply the persisted theme and palette before first paint:
//   <script src="_content/SollyUI/solly-boot.js"></script>
(function () {
    try {
        var root = document.documentElement;
        var theme = localStorage.getItem('solly-theme');
        if (theme) {
            if (theme === 'auto') {
                theme = window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
            }
            root.setAttribute('data-solly-theme', theme);
        } else if (!root.hasAttribute('data-solly-theme')) {
            root.setAttribute('data-solly-theme', 'dark');
        }

        var palette = JSON.parse(localStorage.getItem('solly-palette') || 'null');
        if (palette && palette.length === 3) {
            root.style.setProperty('--s-h', String(palette[0]));
            root.style.setProperty('--s-s', palette[1] + '%');
            root.style.setProperty('--s-l', palette[2] + '%');
        }
    } catch (e) {
        // storage unavailable (private mode, sandboxed iframe) — keep defaults
    }
})();
