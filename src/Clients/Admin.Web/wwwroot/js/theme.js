window.travelhubTheme = {
    get: function () {
        return document.documentElement.getAttribute('data-theme') || 'light';
    },
    set: function (theme) {
        var value = theme === 'dark' ? 'dark' : 'light';
        document.documentElement.setAttribute('data-theme', value);
        var link = document.getElementById('radzen-theme');
        if (link) {
            link.setAttribute('href', '/_content/Radzen.Blazor/css/' + (value === 'dark' ? 'dark.css' : 'default.css'));
        }
        try {
            localStorage.setItem('th-theme', value);
        } catch (e) {
            // Private mode may block storage; the theme still applies for this page.
        }
        var meta = document.querySelector('meta[name="theme-color"]');
        if (meta) {
            meta.setAttribute('content', value === 'dark' ? '#081426' : '#0b6bcb');
        }
        return value;
    },
    toggle: function () {
        return this.set(this.get() === 'dark' ? 'light' : 'dark');
    }
};
