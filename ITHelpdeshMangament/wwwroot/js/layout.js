/* wwwroot/js/layout.js
   Shared layout behaviour: sticky header shadow, back-to-top button,
   mobile sidebar toggle. */
(function () {
    'use strict';

    var sticky = document.querySelector('.js-sticky');
    var backToTop = document.getElementById('backToTop');
    var toggle = document.getElementById('sidebarToggle');
    var backdrop = document.getElementById('sidebarBackdrop');

    function onScroll() {
        var y = window.scrollY || document.documentElement.scrollTop;
        if (sticky) sticky.classList.toggle('is-scrolled', y > 8);
        if (backToTop) backToTop.classList.toggle('show', y > 300);
    }

    function setSidebar(open) {
        document.body.classList.toggle('sidebar-open', open);
        if (toggle) toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
    }

    if (backToTop) {
        backToTop.addEventListener('click', function () {
            window.scrollTo({ top: 0, behavior: 'smooth' });
        });
    }

    if (toggle) {
        toggle.addEventListener('click', function () {
            setSidebar(!document.body.classList.contains('sidebar-open'));
        });
    }

    if (backdrop) {
        backdrop.addEventListener('click', function () { setSidebar(false); });
    }

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') setSidebar(false);
    });

    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();
})();