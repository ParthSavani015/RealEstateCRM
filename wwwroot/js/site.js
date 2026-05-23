/* ================================================================
   Real Estate CRM - Main JavaScript
   ================================================================ */

document.addEventListener('DOMContentLoaded', () => {
    initThemeToggle();
    initSidebarToggle();
    initMobileMenu();
    initUserDropdown();
    initNotificationDropdown();
    initModals();
    initAnimations();
    closeDropdownsOnOutsideClick();
});

/* ── Theme Toggle (Light/Dark) ── */
function initThemeToggle() {
    const toggle = document.getElementById('themeToggle');
    if (!toggle) return;

    const saved = localStorage.getItem('theme');
    if (saved === 'dark') {
        document.documentElement.setAttribute('data-theme', 'dark');
    }

    toggle.addEventListener('click', () => {
        const isDark = document.documentElement.getAttribute('data-theme') === 'dark';
        if (isDark) {
            document.documentElement.removeAttribute('data-theme');
            localStorage.setItem('theme', 'light');
        } else {
            document.documentElement.setAttribute('data-theme', 'dark');
            localStorage.setItem('theme', 'dark');
        }
    });
}

/* ── Sidebar Toggle ── */
function initSidebarToggle() {
    const btn = document.getElementById('sidebarToggle');
    if (!btn) return;

    const saved = localStorage.getItem('sidebar-collapsed');
    if (saved === 'true') {
        document.body.classList.add('sidebar-collapsed');
    }

    btn.addEventListener('click', () => {
        document.body.classList.toggle('sidebar-collapsed');
        localStorage.setItem('sidebar-collapsed', document.body.classList.contains('sidebar-collapsed'));
    });
}

/* ── Mobile Menu ── */
function initMobileMenu() {
    const btn = document.getElementById('mobileMenuBtn');
    const sidebar = document.querySelector('.sidebar');
    const overlay = document.getElementById('mobileOverlay');
    if (!btn || !sidebar || !overlay) return;

    btn.addEventListener('click', () => {
        sidebar.classList.toggle('mobile-open');
        overlay.classList.toggle('show');
    });

    overlay.addEventListener('click', () => {
        sidebar.classList.remove('mobile-open');
        overlay.classList.remove('show');
    });
}

/* ── User Dropdown ── */
function initUserDropdown() {
    const trigger = document.getElementById('userMenuTrigger');
    const dropdown = document.getElementById('userDropdown');
    if (!trigger || !dropdown) return;

    trigger.addEventListener('click', (e) => {
        e.stopPropagation();
        dropdown.classList.toggle('show');
        // Close notification dropdown
        closeNotificationDropdown();
    });
}

/* ── Notification Dropdown ── */
function initNotificationDropdown() {
    const btn = document.getElementById('notificationBtn');
    const dropdown = document.getElementById('notificationDropdown');
    if (!btn || !dropdown) return;

    btn.addEventListener('click', (e) => {
        e.stopPropagation();
        dropdown.classList.toggle('show');
        // Close user dropdown
        closeUserDropdown();
    });
}

function closeUserDropdown() {
    const dropdown = document.getElementById('userDropdown');
    if (dropdown) dropdown.classList.remove('show');
}

function closeNotificationDropdown() {
    const dropdown = document.getElementById('notificationDropdown');
    if (dropdown) dropdown.classList.remove('show');
}

/* ── Close Dropdowns on Outside Click ── */
function closeDropdownsOnOutsideClick() {
    document.addEventListener('click', () => {
        closeUserDropdown();
        closeNotificationDropdown();
    });
}

/* ── Modals ── */
function initModals() {
    // Delegate modal open clicks
    document.querySelectorAll('[data-modal]').forEach(btn => {
        btn.addEventListener('click', () => {
            const modalId = btn.getAttribute('data-modal');
            openModal(modalId);
        });
    });

    // Close modal on overlay click
    document.querySelectorAll('.modal-overlay').forEach(overlay => {
        overlay.addEventListener('click', (e) => {
            if (e.target === overlay) {
                closeModal(overlay.id);
            }
        });
    });

    // Close modal on close button click
    document.querySelectorAll('.modal-close').forEach(btn => {
        btn.addEventListener('click', () => {
            const overlay = btn.closest('.modal-overlay');
            if (overlay) closeModal(overlay.id);
        });
    });

    // Close modal on cancel button
    document.querySelectorAll('[data-dismiss="modal"]').forEach(btn => {
        btn.addEventListener('click', () => {
            const overlay = btn.closest('.modal-overlay');
            if (overlay) closeModal(overlay.id);
        });
    });
}

function openModal(id) {
    const modal = document.getElementById(id);
    if (modal) {
        modal.classList.add('show');
        document.body.style.overflow = 'hidden';
    }
}

function closeModal(id) {
    const modal = document.getElementById(id);
    if (modal) {
        modal.classList.remove('show');
        document.body.style.overflow = '';
    }
}

/* ── Animations ── */
function initAnimations() {
    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('animate-in');
                observer.unobserve(entry.target);
            }
        });
    }, { threshold: 0.1 });

    document.querySelectorAll('.stat-card, .card, .property-card').forEach(el => {
        observer.observe(el);
    });
}

/* ── Chart Helpers ── */
function formatCurrency(value) {
    return '₹' + value.toLocaleString('en-IN');
}

function formatNumber(value) {
    if (value >= 10000000) return (value / 10000000).toFixed(1) + ' Cr';
    if (value >= 100000) return (value / 100000).toFixed(1) + ' L';
    if (value >= 1000) return (value / 1000).toFixed(1) + 'K';
    return value.toString();
}

/* ── Sidebar Nav Group Toggle ── */
function toggleNavGroup(trigger) {
    const group = trigger.closest('.nav-group');
    if (group) {
        group.classList.toggle('open');
    }
}
