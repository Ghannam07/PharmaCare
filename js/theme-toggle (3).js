// theme-toggle.js
document.addEventListener('DOMContentLoaded', function () {
    const themeToggleBtn = document.getElementById('theme-toggle-btn');
    const moonIcon = document.querySelector('.moon-icon');
    const sunIcon = document.querySelector('.sun-icon');

    // Animation function
    function animateIcon(icon) {
        icon.style.animation = 'rotate 0.5s ease';
        setTimeout(() => {
            icon.style.animation = '';
        }, 500);
    }

    // Load saved theme
    const currentTheme = localStorage.getItem('theme') || 'light';
    if (currentTheme === 'dark') {
        document.body.classList.add('dark-mode');
        moonIcon.style.display = 'none';
        sunIcon.style.display = 'inline';
    }

    // Toggle theme with animation
    themeToggleBtn.addEventListener('click', function () {
        document.body.classList.toggle('dark-mode');

        if (document.body.classList.contains('dark-mode')) {
            localStorage.setItem('theme', 'dark');
            animateIcon(sunIcon);
            moonIcon.style.display = 'none';
            sunIcon.style.display = 'inline';
        } else {
            localStorage.setItem('theme', 'light');
            animateIcon(moonIcon);
            moonIcon.style.display = 'inline';
            sunIcon.style.display = 'none';
        }
    });
});

document.addEventListener('DOMContentLoaded', () => {
    const themeToggleBtn = document.getElementById('theme-toggle-btn');
    const moonIcon = themeToggleBtn?.querySelector('.moon-icon');
    const sunIcon = themeToggleBtn?.querySelector('.sun-icon');

    // Ensure the button and icons exist
    if (!themeToggleBtn || !moonIcon || !sunIcon) {
        console.error('Theme toggle elements not found. Check your HTML.');
        return;
    }

    // Function to apply theme
    function applyTheme(isDark) {
        document.body.classList.toggle('dark-mode', isDark);

        // Update icon visibility and animation
        if (isDark) {
            moonIcon.style.display = 'none';
            sunIcon.style.display = 'inline';
        } else {
            moonIcon.style.display = 'inline';
            sunIcon.style.display = 'none';
        }

        // Save theme preference
        localStorage.setItem('theme', isDark ? 'dark' : 'light');
    }

    // Check for saved theme preference
    const savedTheme = localStorage.getItem('theme');

    // Apply saved theme or default to light mode
    if (savedTheme === 'dark') {
        applyTheme(true);
    } else {
        applyTheme(false);
    }

    // Add click event listener
    themeToggleBtn.addEventListener('click', () => {
        const isDarkMode = !document.body.classList.contains('dark-mode');
        applyTheme(isDarkMode);
    });

    // Add transitions for smooth theme switching
    document.body.style.transition = 'background-color 0.3s ease, color 0.3s ease';
});