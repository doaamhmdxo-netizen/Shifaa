(() => {
    const toggle = document.querySelector('.mobile-nav-toggle');
    const nav = document.querySelector('#public-nav');
    if (toggle && nav) {
        const updateMenuLabel = open => {
            const english = (localStorage.getItem('shifaa-language') || localStorage.getItem('shifaa-auth-language')) === 'en';
            toggle.setAttribute('aria-label', english ? (open ? 'Close menu' : 'Open menu') : (open ? 'إغلاق القائمة' : 'فتح القائمة'));
        };
        updateMenuLabel(nav.classList.contains('is-open'));
        window.addEventListener('shifaa:languagechange', () => updateMenuLabel(nav.classList.contains('is-open')));
        toggle.addEventListener('click', () => {
            const open = nav.classList.toggle('is-open');
            toggle.setAttribute('aria-expanded', String(open));
            updateMenuLabel(open);
        });
        nav.querySelectorAll('a').forEach(link => link.addEventListener('click', () => {
            nav.classList.remove('is-open');
            toggle.setAttribute('aria-expanded', 'false');
            updateMenuLabel(false);
        }));
    }

    const revealItems = document.querySelectorAll('[data-reveal]');
    if ('IntersectionObserver' in window) {
        const observer = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add('is-visible');
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.12 });
        revealItems.forEach(item => observer.observe(item));
    } else {
        revealItems.forEach(item => item.classList.add('is-visible'));
    }
})();